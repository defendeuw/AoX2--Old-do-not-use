using Microsoft.Win32;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace AoX.Client;

public class TapAdapter : IDisposable
{
    private const string TAP_WIN_COMPONENT_ID = "tap0901";
    private const uint FILE_ATTRIBUTE_SYSTEM = 0x4;
    private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint OPEN_EXISTING = 3;
    
    // TAP IOCTLs - correct codes for TAP-Windows
    private const uint TAP_WIN_IOCTL_GET_MAC = 0x00170001;
    private const uint TAP_WIN_IOCTL_CONFIG_TUN = 0x0017000A;
    private const uint TAP_WIN_IOCTL_SET_MEDIA_STATUS = 0x00170006;
    
    private IntPtr _handle = IntPtr.Zero;
    private string? _devicePath;
    private string? _adapterName;
    private bool _isOpen = false;
    private int _lastError = 0;
    
    public bool IsOpen => _isOpen;
    public string? AdapterName => _adapterName;
    public int LastError => _lastError;
    
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile);
    
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(
        IntPtr hDevice,
        uint dwIoControlCode,
        byte[] lpInBuffer,
        int nInBufferSize,
        byte[] lpOutBuffer,
        int nOutBufferSize,
        out int lpBytesReturned,
        IntPtr lpOverlapped);
    
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReadFile(
        IntPtr hFile,
        byte[] lpBuffer,
        uint nNumberOfBytesToRead,
        out uint lpNumberOfBytesRead,
        IntPtr lpOverlapped);
    
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool WriteFile(
        IntPtr hFile,
        byte[] lpBuffer,
        uint nNumberOfBytesToWrite,
        out uint lpNumberOfBytesWritten,
        IntPtr lpOverlapped);
    
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
    
    public static bool IsRunningAsAdmin()
    {
        try
        {
            var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }
    
    public bool FindAndOpenAdapter()
    {
        try
        {
            // Find TAP adapter in registry
            var adaptersKey = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4D36E972-E325-11CE-BFC1-08002BE10318}");
            if (adaptersKey == null) return false;
            
            foreach (var subKeyName in adaptersKey.GetSubKeyNames())
            {
                var adapterKey = adaptersKey.OpenSubKey(subKeyName);
                if (adapterKey == null) continue;
                
                var componentId = adapterKey.GetValue("ComponentId")?.ToString();
                if (componentId != null && componentId.Equals(TAP_WIN_COMPONENT_ID, StringComparison.OrdinalIgnoreCase))
                {
                    var netCfgInstanceId = adapterKey.GetValue("NetCfgInstanceId")?.ToString();
                    if (netCfgInstanceId != null)
                    {
                        _adapterName = GetAdapterName(netCfgInstanceId);
                        
                        // Try different device path formats
                        var pathsToTry = new[]
                        {
                            $@"\\.\Global\{netCfgInstanceId}.tap",
                            $@"\\.\{netCfgInstanceId}.tap",
                            $@"\\.\Global\{netCfgInstanceId}",
                            $@"\\.\{netCfgInstanceId}"
                        };
                        
                        foreach (var path in pathsToTry)
                        {
                            Debug.WriteLine($"Trying TAP device path: {path}");
                            
                            _handle = CreateFile(
                                path,
                                GENERIC_READ | GENERIC_WRITE,
                                0,
                                IntPtr.Zero,
                                OPEN_EXISTING,
                                FILE_ATTRIBUTE_SYSTEM | FILE_FLAG_OVERLAPPED,
                                IntPtr.Zero);
                            
                            if (_handle != IntPtr.Zero && _handle.ToInt64() != -1)
                            {
                                _devicePath = path;
                                _isOpen = true;
                                Debug.WriteLine($"TAP adapter opened successfully: {_adapterName} at {path}");
                                return true;
                            }
                            else
                            {
                                var error = Marshal.GetLastWin32Error();
                                Debug.WriteLine($"Failed to open {path}. Error code: {error}");
                            }
                        }
                    }
                }
            }
            
            Debug.WriteLine("No TAP adapter found");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error finding TAP adapter: {ex.Message}");
            return false;
        }
    }
    
    private string? GetAdapterName(string netCfgInstanceId)
    {
        try
        {
            var connectionKey = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Network\{{4D36E972-E325-11CE-BFC1-08002BE10318}}\{netCfgInstanceId}\Connection");
            return connectionKey?.GetValue("Name")?.ToString();
        }
        catch
        {
            return null;
        }
    }
    
    public bool ConfigureAdapter(string virtualIp, string netmask = "255.255.255.0")
    {
        if (!_isOpen) return false;
        
        try
        {
            Debug.WriteLine($"Configuring TAP adapter {_adapterName} with IP {virtualIp}");
            
            // Method 1: Try using netsh directly (more reliable)
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"interface ip set address \"{_adapterName}\" static {virtualIp} {netmask}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                
                using (var process = System.Diagnostics.Process.Start(psi))
                {
                    process?.WaitForExit(5000);
                    var output = process?.StandardOutput.ReadToEnd();
                    var error = process?.StandardError.ReadToEnd();
                    
                    Debug.WriteLine($"netsh output: {output}");
                    if (!string.IsNullOrEmpty(error))
                        Debug.WriteLine($"netsh error: {error}");
                    
                    if (process?.ExitCode == 0)
                    {
                        Debug.WriteLine("TAP adapter configured successfully via netsh");
                        
                        // Set media status to connected
                        var statusBuffer = new byte[] { 1, 0, 0, 0 };
                        DeviceIoControl(
                            _handle,
                            TAP_WIN_IOCTL_SET_MEDIA_STATUS,
                            statusBuffer,
                            statusBuffer.Length,
                            statusBuffer,
                            statusBuffer.Length,
                            out _,
                            IntPtr.Zero);
                        
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"netsh method failed: {ex.Message}");
            }
            
            // Method 2: Try IOCTL (fallback)
            Debug.WriteLine("Trying IOCTL method...");
            
            // Parse IP and netmask
            var ipBytes = IPAddress.Parse(virtualIp).GetAddressBytes();
            var maskBytes = IPAddress.Parse(netmask).GetAddressBytes();
            var networkBytes = new byte[4];
            
            for (int i = 0; i < 4; i++)
            {
                networkBytes[i] = (byte)(ipBytes[i] & maskBytes[i]);
            }
            
            // Create config buffer: [network][ip][netmask]
            var configBuffer = new byte[12];
            Buffer.BlockCopy(networkBytes, 0, configBuffer, 0, 4);
            Buffer.BlockCopy(ipBytes, 0, configBuffer, 4, 4);
            Buffer.BlockCopy(maskBytes, 0, configBuffer, 8, 4);
            
            // Send config to TAP adapter
            var success = DeviceIoControl(
                _handle,
                TAP_WIN_IOCTL_CONFIG_TUN,
                configBuffer,
                configBuffer.Length,
                configBuffer,
                configBuffer.Length,
                out _,
                IntPtr.Zero);
            
            if (!success)
            {
                _lastError = Marshal.GetLastWin32Error();
                Debug.WriteLine($"Failed to configure TAP adapter via IOCTL. Error code: {_lastError}");
                return false;
            }
            
            // Set media status to connected
            var statusBuffer2 = new byte[] { 1, 0, 0, 0 };
            success = DeviceIoControl(
                _handle,
                TAP_WIN_IOCTL_SET_MEDIA_STATUS,
                statusBuffer2,
                statusBuffer2.Length,
                statusBuffer2,
                statusBuffer2.Length,
                out _,
                IntPtr.Zero);
            
            if (!success)
            {
                _lastError = Marshal.GetLastWin32Error();
                Debug.WriteLine($"Failed to set media status via IOCTL. Error code: {_lastError}");
                return false;
            }
            
            Debug.WriteLine($"TAP adapter configured with IP: {virtualIp}");
            
            // Also configure via netsh for proper routing
            ConfigureNetworkInterface(virtualIp, netmask);
            
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error configuring adapter: {ex.Message}");
            return false;
        }
    }
    
    private void ConfigureNetworkInterface(string ip, string netmask)
    {
        try
        {
            // Use netsh to set IP address
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"interface ip set address \"{_adapterName}\" static {ip} {netmask}",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    Verb = "runas"
                }
            };
            
            process.Start();
            process.WaitForExit(5000);
            
            Debug.WriteLine($"Network interface configured: {process.StandardOutput.ReadToEnd()}");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error configuring network interface: {ex.Message}");
        }
    }
    
    public async Task<byte[]?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        if (!_isOpen) return null;
        
        var buffer = new byte[2048];
        
        return await Task.Run(() =>
        {
            if (ReadFile(_handle, buffer, (uint)buffer.Length, out uint bytesRead, IntPtr.Zero))
            {
                if (bytesRead > 0)
                {
                    var packet = new byte[bytesRead];
                    Buffer.BlockCopy(buffer, 0, packet, 0, (int)bytesRead);
                    return packet;
                }
            }
            return null;
        }, cancellationToken);
    }
    
    public bool WritePacket(byte[] packet)
    {
        if (!_isOpen || packet == null || packet.Length == 0) return false;
        
        return WriteFile(_handle, packet, (uint)packet.Length, out _, IntPtr.Zero);
    }
    
    public void Dispose()
    {
        if (_isOpen && _handle != IntPtr.Zero)
        {
            CloseHandle(_handle);
            _handle = IntPtr.Zero;
            _isOpen = false;
            Debug.WriteLine("TAP adapter closed");
        }
    }
}
