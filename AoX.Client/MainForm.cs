using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace AoX.Client
{
    public class MainForm : Form
    {
        private DiscordUser _user;
        private string _accessToken;
        private RelayConnection? _relay;
        private TapAdapter? _tapAdapter;
        private Label _statusLabel;
        private Label _virtualIpLabel;
        private Label _playerCountLabel;
        private Label _pingLabel;
        private Button _connectButton;
        private System.Windows.Forms.Timer _connectAnimationTimer;
        private int _connectAnimationState = 0;
        private ListBox _usersListBox;
        private Dictionary<string, ConnectedUser> _connectedUsers = new();

        public MainForm(DiscordUser user, string accessToken)
        {
            _user = user;
            _accessToken = accessToken;
            _statusLabel = new Label();
            _virtualIpLabel = new Label();
            _playerCountLabel = new Label();
            _pingLabel = new Label();
            _connectButton = new Button();
            _usersListBox = new ListBox();
            
            _connectAnimationTimer = new System.Windows.Forms.Timer();
            _connectAnimationTimer.Interval = 300;
            _connectAnimationTimer.Tick += (s, e) =>
            {
                _connectAnimationState = (_connectAnimationState + 1) % 4;
                var dots = new string('.', _connectAnimationState);
                _connectButton.Text = $"Connecting{dots}";
            };

            Text = "AoX Client - Connected";
            StartPosition = FormStartPosition.CenterScreen;
            Width = 1000;
            Height = 700;

            var headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 100,
                BackColor = Color.FromArgb(32, 34, 37)
            };

            var avatarBox = new PictureBox
            {
                Width = 64,
                Height = 64,
                Top = 18,
                Left = 20,
                SizeMode = PictureBoxSizeMode.StretchImage
            };

            Task.Run(async () =>
            {
                try
                {
                    using var client = new System.Net.Http.HttpClient();
                    var imageBytes = await client.GetByteArrayAsync(_user.AvatarUrl);
                    using var ms = new MemoryStream(imageBytes);
                    var img = Image.FromStream(ms);
                    Invoke(() => avatarBox.Image = img);
                }
                catch { }
            });

            var nameLabel = new Label
            {
                Text = _user.DisplayName,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Top = 20,
                Left = 95
            };

            var idLabel = new Label
            {
                Text = $"Discord ID: {_user.Id}",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.LightGray,
                AutoSize = true,
                Top = 50,
                Left = 95
            };

            _statusLabel = new Label
            {
                Text = "● Connecting...",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.Yellow,
                AutoSize = true,
                Top = 20,
                Left = 800
            };

            _pingLabel = new Label
            {
                Text = "Ping: --ms",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.LightGray,
                AutoSize = true,
                Top = 45,
                Left = 800
            };

            headerPanel.Controls.AddRange(new Control[] { avatarBox, nameLabel, idLabel, _statusLabel, _pingLabel });

            // Virtual IP panel
            var ipPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(40, 42, 45),
                Padding = new Padding(20, 10, 20, 10)
            };

            _virtualIpLabel = new Label
            {
                Text = "Virtual IP: Not assigned",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                ForeColor = Color.LightSkyBlue,
                AutoSize = true,
                Top = 15,
                Left = 20
            };

            var copyIpButton = new Button
            {
                Text = "Copy My IP",
                Font = new Font("Segoe UI", 10),
                Width = 120,
                Height = 35,
                Top = 10,
                Left = 300,
                BackColor = Color.FromArgb(88, 101, 242),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            copyIpButton.FlatAppearance.BorderSize = 0;
            copyIpButton.Click += (s, e) =>
            {
                if (_relay?.VirtualIp != null)
                {
                    Clipboard.SetText(_relay.VirtualIp);
                    MessageBox.Show($"Copied {_relay.VirtualIp} to clipboard!", "IP Copied", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };

            _connectButton = new Button
            {
                Text = "Connect",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Width = 180,
                Height = 40,
                Top = 8,
                Left = 750,
                BackColor = Color.FromArgb(67, 181, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _connectButton.FlatAppearance.BorderSize = 0;
            _connectButton.Click += async (s, e) =>
            {
                if (_relay == null || !_relay.IsConnected)
                {
                    await ConnectToRelayAsync();
                }
                else
                {
                    await DisconnectFromRelay();
                }
            };

            var infoLabel = new Label
            {
                Text = "🎮 Launch Armies of Exigo and look for LAN games at the IPs below",
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.LightGray,
                AutoSize = true,
                Top = 50,
                Left = 20
            };

            ipPanel.Controls.AddRange(new Control[] { _virtualIpLabel, copyIpButton, _connectButton, infoLabel });

            // Connected users section
            var usersLabel = new Label
            {
                Text = "Connected Players",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                AutoSize = true,
                Top = 10,
                Left = 20
            };

            _playerCountLabel = new Label
            {
                Text = "0 players online",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.LightGray,
                AutoSize = true,
                Top = 13,
                Left = 200
            };

            _usersListBox = new ListBox
            {
                Top = 45,
                Left = 20,
                Width = 940,
                Height = 450,
                Font = new Font("Consolas", 10),
                BackColor = Color.FromArgb(45, 47, 50),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10)
            };

            contentPanel.Controls.AddRange(new Control[] { usersLabel, _playerCountLabel, _usersListBox });

            Controls.AddRange(new Control[] { headerPanel, ipPanel, contentPanel });

            // Don't auto-connect, user clicks the Connect button
        }

        private async Task ConnectToRelayAsync()
        {
            if (_relay != null && _relay.IsConnected)
                return;

            try
            {
                // Start connecting animation
                _connectButton.Text = "Connecting";
                _connectButton.BackColor = Color.FromArgb(243, 156, 18); // Orange
                _connectButton.Enabled = false;
                _connectAnimationTimer.Start();

                _relay = new RelayConnection("ws://217.154.63.61:8080", _accessToken);
                
                _relay.ConnectionStateChanged += (s, isConnected) =>
                {
                    Invoke(() =>
                    {
                        _statusLabel.Text = isConnected ? "● Connected" : "● Disconnected";
                        _statusLabel.ForeColor = isConnected ? Color.Lime : Color.Red;
                        
                        if (isConnected)
                        {
                            _connectAnimationTimer.Stop();
                            _connectButton.Text = "Disconnect";
                            _connectButton.BackColor = Color.FromArgb(231, 76, 60); // Red
                            _connectButton.Enabled = true;
                            _pingLabel.Text = "Ping: --ms";
                        }
                        else
                        {
                            _connectAnimationTimer.Stop();
                            _connectButton.Text = "Connect";
                            _connectButton.BackColor = Color.FromArgb(67, 181, 129); // Green
                            _connectButton.Enabled = true;
                            _pingLabel.Text = "Ping: --ms";
                            _virtualIpLabel.Text = "Virtual IP: Not assigned";
                        }
                        System.Diagnostics.Debug.WriteLine($"Connection state changed: {isConnected}");
                    });
                };

                _relay.VirtualIpAssigned += async (s, ip) =>
                {
                    await Task.Run(() =>
                    {
                        // Check admin privileges first
                        if (!TapAdapter.IsRunningAsAdmin())
                        {
                            Invoke(() => MessageBox.Show(
                                "The application is not running with administrator privileges.\n\n" +
                                "TAP adapter configuration requires admin rights.\n\n" +
                                "Please restart the application as administrator.",
                                "Administrator Required",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning));
                            return;
                        }
                        
                        // Initialize TAP adapter
                        _tapAdapter = new TapAdapter();
                        
                        if (!_tapAdapter.FindAndOpenAdapter())
                        {
                            Invoke(() => MessageBox.Show(
                                $"Failed to find TAP adapter.\n\n" +
                                $"Adapter Name: {_tapAdapter.AdapterName ?? "Not found"}\n" +
                                $"Is Open: {_tapAdapter.IsOpen}\n\n" +
                                "Make sure TAP-Windows is installed and enabled.",
                                "TAP Error",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error));
                            return;
                        }
                        
                        System.Diagnostics.Debug.WriteLine($"TAP adapter found and opened: {_tapAdapter.AdapterName}");
                        
                        if (!_tapAdapter.ConfigureAdapter(ip))
                        {
                            Invoke(() => MessageBox.Show(
                                $"Failed to configure TAP adapter.\n\n" +
                                $"Windows Error Code: {_tapAdapter.LastError}\n" +
                                $"Adapter: {_tapAdapter.AdapterName}\n\n" +
                                "Common error codes:\n" +
                                "5 = Access Denied (need admin)\n" +
                                "50 = Request not supported\n" +
                                "87 = Invalid parameter\n\n" +
                                "Please ensure you're running as administrator.",
                                "TAP Configuration Error",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error));
                            return;
                        }
                        
                        Invoke(() =>
                        {
                            _virtualIpLabel.Text = $"Virtual IP: {ip}";
                            System.Diagnostics.Debug.WriteLine($"Virtual IP assigned and TAP adapter configured: {ip}");
                        });
                        
                        // Start packet forwarding
                        _ = StartPacketForwarding();
                    });
                };

                _relay.UserConnected += (s, user) =>
                {
                    Invoke(() =>
                    {
                        _connectedUsers[user.VirtualIp] = user;
                        UpdateUsersList();
                        System.Diagnostics.Debug.WriteLine($"User connected: {user.Username} - {user.VirtualIp}");
                    });
                };

                _relay.UserDisconnected += (s, ip) =>
                {
                    Invoke(() =>
                    {
                        _connectedUsers.Remove(ip);
                        UpdateUsersList();
                        System.Diagnostics.Debug.WriteLine($"User disconnected: {ip}");
                    });
                };

                _relay.PacketReceived += (s, packet) =>
                {
                    // Write received packet to TAP adapter
                    if (_tapAdapter != null && packet.Length > 0)
                    {
                        _tapAdapter.WritePacket(packet);
                        System.Diagnostics.Debug.WriteLine($"Wrote {packet.Length} bytes to TAP adapter");
                    }
                };

                _relay.PingUpdated += (s, ping) =>
                {
                    Invoke(() =>
                    {
                        _pingLabel.Text = $"Ping: {ping}ms";
                        _pingLabel.ForeColor = ping < 50 ? Color.Lime : ping < 100 ? Color.Yellow : Color.Orange;
                        UpdateUsersList(); // Update the list to show new ping values
                    });
                };

                _relay.MessageReceived += (s, msg) =>
                {
                    System.Diagnostics.Debug.WriteLine($"Relay message: {msg}");
                    // Don't show MessageBox for every message, just log for now
                    if (msg.Contains("error") || msg.Contains("failed") || msg.Contains("Error") || msg.Contains("Failed"))
                    {
                        Invoke(() =>
                        {
                            MessageBox.Show(msg, "Relay Message", MessageBoxButtons.OK, 
                                msg.Contains("error") || msg.Contains("failed") ? MessageBoxIcon.Error : MessageBoxIcon.Information);
                        });
                    }
                };

                System.Diagnostics.Debug.WriteLine("Starting connection to relay...");
                await _relay.ConnectAsync();
                System.Diagnostics.Debug.WriteLine("Connection attempt completed");
            }
            catch (Exception ex)
            {
                _connectAnimationTimer.Stop();
                _connectButton.Text = "Connect";
                _connectButton.BackColor = Color.FromArgb(67, 181, 129); // Green
                _connectButton.Enabled = true;
                
                System.Diagnostics.Debug.WriteLine($"ConnectToRelayAsync exception: {ex}");
                MessageBox.Show($"Failed to connect to relay server:\n{ex.Message}", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task DisconnectFromRelay()
        {
            try
            {
                _tapAdapter?.Dispose();
                _tapAdapter = null;
                
                if (_relay != null)
                {
                    await _relay.DisconnectAsync();
                    _relay = null;
                }
                
                _connectedUsers.Clear();
                UpdateUsersList();
                
                _connectButton.Text = "Connect";
                _connectButton.BackColor = Color.FromArgb(67, 181, 129); // Green
                _statusLabel.Text = "● Disconnected";
                _statusLabel.ForeColor = Color.Red;
                _pingLabel.Text = "Ping: --ms";
                _virtualIpLabel.Text = "Virtual IP: Not assigned";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error disconnecting: {ex.Message}", "Disconnect Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateUsersList()
        {
            _usersListBox.Items.Clear();
            
            // Add yourself first
            if (_relay?.VirtualIp != null)
            {
                var myPing = _relay.Ping;
                _usersListBox.Items.Add($"{"YOU",-20} {_relay.VirtualIp,-15} {myPing,4}ms  (Host from this IP or join others)");
                _usersListBox.Items.Add(""); // Blank line
            }
            
            var otherPlayers = _connectedUsers.Values.OrderBy(u => u.VirtualIp).ToList();
            
            foreach (var user in otherPlayers)
            {
                _usersListBox.Items.Add($"{user.Username,-20} {user.VirtualIp,-15} {user.Ping,4}ms  (Connect to this IP)");
            }

            // Update player count (including yourself)
            var totalPlayers = otherPlayers.Count + (_relay?.VirtualIp != null ? 1 : 0);
            _playerCountLabel.Text = $"{totalPlayers} player{(totalPlayers != 1 ? "s" : "")} online (Max: 20)";
            _playerCountLabel.ForeColor = totalPlayers >= 15 ? Color.LightGreen : Color.LightGray;
            
            if (_usersListBox.Items.Count == 0 || (_usersListBox.Items.Count == 2 && _relay?.VirtualIp != null))
            {
                _usersListBox.Items.Add("(Waiting for other players to connect...)");
            }
        }

        private async Task StartPacketForwarding()
        {
            System.Diagnostics.Debug.WriteLine("Starting packet forwarding loop...");
            
            while (_tapAdapter != null && _relay?.IsConnected == true)
            {
                try
                {
                    var packet = await _tapAdapter.ReadPacketAsync();
                    
                    if (packet != null && packet.Length > 0)
                    {
                        // Forward packet to relay server
                        await _relay.SendPacketAsync(packet);
                        System.Diagnostics.Debug.WriteLine($"Forwarded {packet.Length} bytes to relay");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Packet forwarding error: {ex.Message}");
                    break;
                }
            }
            
            System.Diagnostics.Debug.WriteLine("Packet forwarding loop stopped");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _connectAnimationTimer?.Stop();
            _connectAnimationTimer?.Dispose();
            _tapAdapter?.Dispose();
            _relay?.Dispose();
            base.OnFormClosing(e);
        }
    }
}
