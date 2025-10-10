using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace AoX.Client;

public class RelayConnection : IDisposable
{
    private readonly string _relayUrl;
    private readonly string _accessToken;
    private ClientWebSocket? _ws;
    private CancellationTokenSource? _cts;
    private Task? _receiveTask;
    private Task? _pingTask;
    private long _lastPingTimestamp;
    private int _currentPing = 0;
    
    public event EventHandler<string>? MessageReceived;
    public event EventHandler<string>? VirtualIpAssigned;
    public event EventHandler<ConnectedUser>? UserConnected;
    public event EventHandler<string>? UserDisconnected;
    public event EventHandler<bool>? ConnectionStateChanged;
    public event EventHandler<byte[]>? PacketReceived;
    public event EventHandler<int>? PingUpdated;
    
    public bool IsConnected => _ws?.State == WebSocketState.Open;
    public string? VirtualIp { get; private set; }
    public int Ping => _currentPing;
    
    public RelayConnection(string relayUrl, string accessToken)
    {
        _relayUrl = relayUrl;
        _accessToken = accessToken;
    }
    
    public async Task ConnectAsync()
    {
        try
        {
            _ws = new ClientWebSocket();
            _ws.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
            _cts = new CancellationTokenSource();
            _cts.CancelAfter(TimeSpan.FromSeconds(10)); // 10 second timeout
            
            MessageReceived?.Invoke(this, $"Connecting to {_relayUrl}...");
            
            await _ws.ConnectAsync(new Uri(_relayUrl), _cts.Token);
            
            MessageReceived?.Invoke(this, "WebSocket connected, authenticating...");
            ConnectionStateChanged?.Invoke(this, true);
            
            // Reset cancellation token for normal operations
            _cts = new CancellationTokenSource();
            
            // Send auth message
            var authMsg = new
            {
                type = "auth",
                token = _accessToken
            };
            await SendMessageAsync(JsonSerializer.Serialize(authMsg));
            
            // Start receiving messages
            _receiveTask = Task.Run(ReceiveLoop);
            
            // Start heartbeat
            _ = Task.Run(HeartbeatLoop);
            
            // Start ping measurement
            _pingTask = Task.Run(PingLoop);
        }
        catch (OperationCanceledException)
        {
            MessageReceived?.Invoke(this, "Connection timeout - Cannot reach relay server at " + _relayUrl);
            ConnectionStateChanged?.Invoke(this, false);
            throw new Exception("Connection timeout");
        }
        catch (WebSocketException ex)
        {
            MessageReceived?.Invoke(this, $"WebSocket error: {ex.Message} (ErrorCode: {ex.WebSocketErrorCode})");
            ConnectionStateChanged?.Invoke(this, false);
            throw;
        }
        catch (Exception ex)
        {
            MessageReceived?.Invoke(this, $"Connection failed: {ex.GetType().Name} - {ex.Message}");
            ConnectionStateChanged?.Invoke(this, false);
            throw;
        }
    }
    
    private async Task ReceiveLoop()
    {
        var buffer = new byte[8192]; // Increased for packet data
        
        try
        {
            while (_ws != null && _ws.State == WebSocketState.Open && _cts != null)
            {
                var result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), _cts.Token);
                
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
                    ConnectionStateChanged?.Invoke(this, false);
                    break;
                }
                
                if (result.MessageType == WebSocketMessageType.Binary)
                {
                    // Handle packet data
                    var packet = new byte[result.Count];
                    Array.Copy(buffer, packet, result.Count);
                    PacketReceived?.Invoke(this, packet);
                }
                else if (result.MessageType == WebSocketMessageType.Text)
                {
                    var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                    await HandleMessageAsync(message);
                }
            }
        }
        catch (Exception ex)
        {
            MessageReceived?.Invoke(this, $"Receive error: {ex.Message}");
            ConnectionStateChanged?.Invoke(this, false);
        }
    }
    
    private async Task HandleMessageAsync(string message)
    {
        try
        {
            var doc = JsonDocument.Parse(message);
            var root = doc.RootElement;
            var type = root.GetProperty("type").GetString();
            
            switch (type)
            {
                case "auth_success":
                    // Server sends "virtualIP" with capital IP
                    VirtualIp = root.GetProperty("virtualIP").GetString();
                    VirtualIpAssigned?.Invoke(this, VirtualIp!);
                    
                    // Get connected users list
                    if (root.TryGetProperty("connectedUsers", out var users))
                    {
                        foreach (var user in users.EnumerateArray())
                        {
                            var connectedUser = new ConnectedUser
                            {
                                Username = user.GetProperty("username").GetString()!,
                                Avatar = user.TryGetProperty("avatar", out var avatarProp) ? avatarProp.GetString() : null,
                                VirtualIp = user.GetProperty("virtualIP").GetString()!
                            };
                            UserConnected?.Invoke(this, connectedUser);
                        }
                    }
                    break;
                    
                case "auth_error":
                    var error = root.GetProperty("message").GetString();
                    MessageReceived?.Invoke(this, $"Auth failed: {error}");
                    break;
                    
                case "user_connected":
                    var newUser = new ConnectedUser
                    {
                        Username = root.GetProperty("username").GetString()!,
                        Avatar = root.TryGetProperty("avatar", out var newAvatar) ? newAvatar.GetString() : null,
                        VirtualIp = root.GetProperty("virtualIP").GetString()!
                    };
                    UserConnected?.Invoke(this, newUser);
                    break;
                    
                case "user_disconnected":
                    var disconnectedIp = root.GetProperty("virtualIP").GetString();
                    UserDisconnected?.Invoke(this, disconnectedIp!);
                    break;
                    
                case "packet":
                    // Handle game packet forwarding (future implementation)
                    break;
                    
                case "presence":
                    // Update full user list from server
                    if (root.TryGetProperty("players", out var players))
                    {
                        // Clear and rebuild the connected users list
                        foreach (var player in players.EnumerateArray())
                        {
                            var user = new ConnectedUser
                            {
                                Username = player.GetProperty("username").GetString()!,
                                Avatar = player.TryGetProperty("avatar", out var avatar) ? avatar.GetString() : null,
                                VirtualIp = player.GetProperty("virtual_ip").GetString()!,
                                Ping = player.TryGetProperty("ping", out var ping) ? ping.GetInt32() : 0
                            };
                            UserConnected?.Invoke(this, user);
                        }
                    }
                    break;
                    
                case "pong":
                    // Calculate ping from round-trip time
                    if (root.TryGetProperty("timestamp", out var timestamp))
                    {
                        var sentTime = timestamp.GetInt64();
                        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                        _currentPing = (int)(now - sentTime);
                        PingUpdated?.Invoke(this, _currentPing);
                        
                        // Report ping to server
                        await SendMessageAsync(JsonSerializer.Serialize(new { type = "update_ping", ping = _currentPing }));
                    }
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageReceived?.Invoke(this, $"Message handling error: {ex.Message}");
        }
        
        await Task.CompletedTask;
    }
    
    private async Task HeartbeatLoop()
    {
        try
        {
            while (_ws != null && _ws.State == WebSocketState.Open && _cts != null)
            {
                await Task.Delay(30000, _cts.Token); // Every 30 seconds
                
                if (_ws.State == WebSocketState.Open)
                {
                    var heartbeat = new { type = "heartbeat" };
                    await SendMessageAsync(JsonSerializer.Serialize(heartbeat));
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal cancellation
        }
        catch (Exception ex)
        {
            MessageReceived?.Invoke(this, $"Heartbeat error: {ex.Message}");
        }
    }
    
    private async Task SendMessageAsync(string message)
    {
        if (_ws?.State == WebSocketState.Open)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
        }
    }
    
    private async Task PingLoop()
    {
        try
        {
            await Task.Delay(1000); // Wait 1 second after connection
            
            while (_ws != null && _ws.State == WebSocketState.Open && _cts != null && !_cts.Token.IsCancellationRequested)
            {
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await SendMessageAsync(JsonSerializer.Serialize(new { type = "ping", timestamp }));
                
                await Task.Delay(3000, _cts.Token); // Ping every 3 seconds
            }
        }
        catch (OperationCanceledException)
        {
            // Normal cancellation
        }
        catch (Exception ex)
        {
            MessageReceived?.Invoke(this, $"Ping error: {ex.Message}");
        }
    }
    
    public async Task SendPacketAsync(byte[] packet)
    {
        if (_ws?.State == WebSocketState.Open)
        {
            await _ws.SendAsync(new ArraySegment<byte>(packet), WebSocketMessageType.Binary, true, CancellationToken.None);
        }
    }
    
    public async Task DisconnectAsync()
    {
        try
        {
            _cts?.Cancel();
            
            if (_ws?.State == WebSocketState.Open)
            {
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
            }
            
            _receiveTask?.Wait(TimeSpan.FromSeconds(2));
            _ws?.Dispose();
            _cts?.Dispose();
            
            ConnectionStateChanged?.Invoke(this, false);
        }
        catch (Exception)
        {
            // Suppress errors during disconnect
        }
    }
    
    public void Dispose()
    {
        try
        {
            _cts?.Cancel();
            
            if (_ws?.State == WebSocketState.Open)
            {
                _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Dispose", CancellationToken.None).Wait(TimeSpan.FromSeconds(2));
            }
            
            _receiveTask?.Wait(TimeSpan.FromSeconds(2));
            _ws?.Dispose();
            _cts?.Dispose();
        }
        catch (Exception)
        {
            // Suppress errors during dispose
        }
    }
}

public class ConnectedUser
{
    public string Username { get; set; } = "";
    public string? Avatar { get; set; }
    public string VirtualIp { get; set; } = "";
    public int Ping { get; set; } = 0;
}
