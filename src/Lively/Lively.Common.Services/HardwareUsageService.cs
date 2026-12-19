using Lively.Helpers.Hardware;
using Lively.Models.Services;
using Microsoft.Win32.SafeHandles;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Lively.Common.Services
{
    public class HardwareUsageService : IHardwareUsageService
    {
        public event EventHandler<HardwareUsageEventArgs> HWMonitor = delegate { };
        private readonly HardwareUsageEventArgs perfData = new HardwareUsageEventArgs();
        private CancellationTokenSource ctsHwMonitor;

        //counter variables
        private PerformanceCounter cpuCounter = null;
        private PerformanceCounter ramCounter = null;
        private PerformanceCounter diskReadCounter = null;
        private PerformanceCounter diskWriteCounter = null;
        private readonly Dictionary<string, (long rx, long tx)> prevNetBytes = new Dictionary<string, (long rx, long tx)>();
        private readonly Stopwatch netStopwatch = Stopwatch.StartNew();
        private int hwTickCount = 0;
        private bool thermalZoneSupported = true;
        private bool acpiThermalSupported = true;
        private bool nvmlSupported = true;
        private bool nvmlInitialized = false;
        private bool storageTempSupported = true;
        private readonly List<PerformanceCounter> thermalZoneCounters = new List<PerformanceCounter>();
        private bool thermalCountersInitialized = false;
        private static readonly string[] EngProcessKeywords = new[]
        {
            "matlab", "fluent", "maxwell", "hfss", "comsol", "simulink",
            "mapdl", "cfx5solve", "mechanical", "ansysed", "abq", "lsdyna",
            "starccm", "python", "msbuild", "dotnet", "cmake", "ninja", "blender", "sldworks"
        };
        private static readonly string[] ExcludedProcessKeywords = new[]
        {
            "lmd", "lmgrd", "flexnet", "license", "mcp-server", "ansysli", "ansyscl", "ansysfww", "crashpad", "service"
        };

        public HardwareUsageService()
        {
            InitializePerfCounters();
        }

        public void Start()
        {
            if (ctsHwMonitor == null)
            {
                ctsHwMonitor = new CancellationTokenSource();
                HWMonitorLoop();
            }
            else
            {
                throw new InvalidOperationException("Service once stopped cannot be restarted!");
            }
        }

        public void Stop()
        {
            ctsHwMonitor?.Cancel();
        }

        private void InitializePerfCounters()
        {
            try
            {
                //hw info
                perfData.NameCpu = SystemInfo.GetCpu().Count != 0 ? SystemInfo.GetCpu()[0] : null;
                perfData.NameGpu = SystemInfo.GetGpu().Count != 0 ? SystemInfo.GetGpu()[0] : null;
                perfData.NameNetCard = GetNetworkCards().Count != 0 ? GetNetworkCards()[0] : null;
                perfData.TotalRam = SystemInfo.GetTotalInstalledMemory();

                //counters
                cpuCounter = new PerformanceCounter
                    ("Processor", "% Processor Time", "_Total");

                ramCounter = new PerformanceCounter
                    ("Memory", "Available MBytes");

                diskReadCounter = new PerformanceCounter("PhysicalDisk", "Disk Read Bytes/sec", "_Total");
                diskWriteCounter = new PerformanceCounter("PhysicalDisk", "Disk Write Bytes/sec", "_Total");
            }
            catch
            {
                //TODO
            }
        }

        private async void HWMonitorLoop()
        {
            try
            {
                await Task.Run(async () =>
                {
                    while (true)
                    {
                        try
                        {
                            ctsHwMonitor.Token.ThrowIfCancellationRequested();
                            perfData.CurrentCpu = perfData.CurrentGpu3D = perfData.CurrentRamAvail = perfData.CurrentNetUp = perfData.CurrentNetDown = 0;
                            perfData.CurrentCpu = cpuCounter.NextValue();
                            perfData.CurrentRamAvail = ramCounter.NextValue();
                            perfData.CurrentDiskRead = diskReadCounter != null ? diskReadCounter.NextValue() : 0f;
                            perfData.CurrentDiskWrite = diskWriteCounter != null ? diskWriteCounter.NextValue() : 0f;
                            var (netDown, netUp) = SampleNetworkSpeed();
                            perfData.CurrentNetDown = netDown;
                            perfData.CurrentNetUp = netUp;

                            if (hwTickCount % 2 == 0)
                            {
                                perfData.ActiveEngProcesses = SampleActiveEngProcesses();
                                if (thermalZoneSupported)
                                    perfData.CurrentCpuTemp = SampleCpuTemp();
                                if (nvmlSupported)
                                    perfData.CurrentGpuTemp = SampleGpuTemp();
                            }
                            if (hwTickCount % 10 == 0)
                            {
                                perfData.DiskSummary = SampleDiskSummary();
                                if (storageTempSupported)
                                    perfData.CurrentDiskTemp = SampleDiskTemp();
                            }
                            hwTickCount++;

                            //min 1sec wait required since some timers use pervious value for calculation.
                            //ref: https://docs.microsoft.com/en-us/archive/blogs/bclteam/how-to-read-performance-counters-ryan-byington
                            perfData.CurrentGpu3D = await GetGPUUsage();
                        }
                        catch (OperationCanceledException)
                        {
                            ctsHwMonitor.Dispose();
                            //ctsHwMonitor = null;
                            break;
                        }
                        catch
                        {
                            //todo: log error.
                        }
                        HWMonitor?.Invoke(this, perfData);
                    }
                });
            }
            finally
            {
                cpuCounter?.Dispose();
                ramCounter?.Dispose();
                diskReadCounter?.Dispose();
                diskWriteCounter?.Dispose();
                foreach (var tc in thermalZoneCounters)
                {
                    try { tc.Dispose(); } catch { }
                }
                thermalZoneCounters.Clear();
                if (nvmlInitialized)
                {
                    try { NvmlNative.nvmlShutdown(); } catch { }
                    nvmlInitialized = false;
                }
            }
        }

        private static string SampleDiskSummary()
        {
            try
            {
                var parts = new List<string>();
                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (!drive.IsReady || drive.DriveType != DriveType.Fixed)
                        continue;
                    var freeGb = Math.Round(drive.AvailableFreeSpace / (1024.0 * 1024 * 1024), 0);
                    parts.Add($"{drive.Name.TrimEnd('\\')} {freeGb:0}G");
                    if (parts.Count >= 4)
                        break;
                }
                return string.Join(" | ", parts);
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string SampleActiveEngProcesses()
        {
            try
            {
                var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var p in Process.GetProcesses())
                {
                    try
                    {
                        var name = p.ProcessName;
                        if (string.IsNullOrEmpty(name))
                            continue;
                        bool excluded = false;
                        foreach (var exKw in ExcludedProcessKeywords)
                        {
                            if (name.IndexOf(exKw, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                excluded = true;
                                break;
                            }
                        }
                        if (excluded)
                            continue;

                        foreach (var kw in EngProcessKeywords)
                        {
                            if (name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                found.Add(name);
                                break;
                            }
                        }
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
                return found.Count > 0 ? string.Join(",", found.OrderBy(x => x)) : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private float SampleCpuTemp()
        {
            // 1. Try Windows "Thermal Zone Information" performance counters (works without Admin on many PCs).
            try
            {
                if (!thermalCountersInitialized)
                {
                    thermalCountersInitialized = true;
                    if (PerformanceCounterCategory.Exists("Thermal Zone Information"))
                    {
                        var cat = new PerformanceCounterCategory("Thermal Zone Information");
                        foreach (var inst in cat.GetInstanceNames())
                        {
                            try
                            {
                                var pc = new PerformanceCounter("Thermal Zone Information", "Temperature", inst, true);
                                _ = pc.NextValue();
                                thermalZoneCounters.Add(pc);
                            }
                            catch { }
                        }
                    }
                }

                float maxCelsius = 0f;
                foreach (var pc in thermalZoneCounters)
                {
                    try
                    {
                        var kelvin = pc.NextValue();
                        var celsius = kelvin - 273.15f;
                        if (celsius > 5f && celsius < 130f && celsius > maxCelsius)
                            maxCelsius = celsius;
                    }
                    catch { }
                }
                if (maxCelsius > 0f)
                    return maxCelsius;
            }
            catch { }

            // 2. Fallback to WMI MSAcpi_ThermalZoneTemperature (usually requires Admin).
            if (acpiThermalSupported)
            {
                try
                {
                    using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var raw = Convert.ToDouble(obj["CurrentTemperature"]);
                        var celsius = (float)((raw - 2732.0) / 10.0);
                        if (celsius > 5f && celsius < 130f)
                            return celsius;
                    }
                }
                catch
                {
                    acpiThermalSupported = false;
                }
            }

            if (thermalZoneCounters.Count == 0 && !acpiThermalSupported)
                thermalZoneSupported = false;
            return 0f;
        }

        private float SampleGpuTemp()
        {
            if (!nvmlSupported)
                return 0f;
            try
            {
                if (!nvmlInitialized)
                {
                    if (NvmlNative.nvmlInit_v2() != 0)
                    {
                        nvmlSupported = false;
                        return 0f;
                    }
                    nvmlInitialized = true;
                }

                if (NvmlNative.nvmlDeviceGetHandleByIndex_v2(0, out IntPtr device) == 0 &&
                    NvmlNative.nvmlDeviceGetTemperature(device, 0, out uint temp) == 0 &&
                    temp > 5 && temp < 130)
                {
                    return temp;
                }
            }
            catch (DllNotFoundException)
            {
                nvmlSupported = false;
            }
            catch (EntryPointNotFoundException)
            {
                nvmlSupported = false;
            }
            catch { }
            return 0f;
        }

        private float SampleDiskTemp()
        {
            // 1. Query NVMe / SATA disk temperature via IOCTL_STORAGE_QUERY_PROPERTY (works without Admin on Win10/11).
            try
            {
                float maxTemp = 0f;
                for (int i = 0; i < 6; i++)
                {
                    using (var handle = StorageNative.CreateFile(
                        @"\\.\PhysicalDrive" + i,
                        0,
                        3,
                        IntPtr.Zero,
                        3,
                        0,
                        IntPtr.Zero))
                    {
                        if (handle.IsInvalid)
                            continue;

                        var query = new StorageNative.STORAGE_PROPERTY_QUERY
                        {
                            PropertyId = 52, // StorageDeviceTemperatureProperty
                            QueryType = 0    // PropertyStandardQuery
                        };
                        var buffer = new byte[512];
                        if (StorageNative.DeviceIoControl(
                            handle,
                            0x002D1400, // IOCTL_STORAGE_QUERY_PROPERTY
                            ref query,
                            Marshal.SizeOf(typeof(StorageNative.STORAGE_PROPERTY_QUERY)),
                            buffer,
                            buffer.Length,
                            out int bytesReturned,
                            IntPtr.Zero) && bytesReturned >= 28)
                        {
                            short infoCount = BitConverter.ToInt16(buffer, 12);
                            if (infoCount > 0)
                            {
                                short temp = BitConverter.ToInt16(buffer, 26);
                                if (temp > 5 && temp < 110 && temp > maxTemp)
                                    maxTemp = temp;
                            }
                        }
                    }
                }
                if (maxTemp > 0f)
                    return maxTemp;
            }
            catch { }

            // 2. Fallback to WMI MSFT_StorageReliabilityCounter (may require Admin).
            if (!storageTempSupported)
                return 0f;
            try
            {
                using var searcher = new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage", "SELECT Temperature FROM MSFT_StorageReliabilityCounter");
                float maxTemp = 0f;
                foreach (ManagementObject obj in searcher.Get())
                {
                    var val = obj["Temperature"];
                    if (val == null)
                        continue;
                    var temp = Convert.ToSingle(val);
                    if (temp > 5f && temp < 110f && temp > maxTemp)
                        maxTemp = temp;
                }
                return maxTemp;
            }
            catch
            {
                storageTempSupported = false;
                return 0f;
            }
        }

        private static class StorageNative
        {
            [StructLayout(LayoutKind.Sequential)]
            public struct STORAGE_PROPERTY_QUERY
            {
                public int PropertyId;
                public int QueryType;
                public byte AdditionalParameters;
            }

            [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
            public static extern SafeFileHandle CreateFile(
                string lpFileName,
                uint dwDesiredAccess,
                uint dwShareMode,
                IntPtr lpSecurityAttributes,
                uint dwCreationDisposition,
                uint dwFlagsAndAttributes,
                IntPtr hTemplateFile);

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool DeviceIoControl(
                SafeFileHandle hDevice,
                uint dwIoControlCode,
                ref STORAGE_PROPERTY_QUERY lpInBuffer,
                int nInBufferSize,
                [Out] byte[] lpOutBuffer,
                int nOutBufferSize,
                out int lpBytesReturned,
                IntPtr lpOverlapped);
        }

        private static class NvmlNative
        {
            [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
            public static extern int nvmlInit_v2();

            [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
            public static extern int nvmlShutdown();

            [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
            public static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

            [DllImport("nvml.dll", CallingConvention = CallingConvention.Cdecl)]
            public static extern int nvmlDeviceGetTemperature(IntPtr device, int sensorType, out uint temp);
        }

        private (float Down, float Up) SampleNetworkSpeed()
        {
            double elapsed = netStopwatch.Elapsed.TotalSeconds;
            if (elapsed < 0.2)
                return (perfData.CurrentNetDown, perfData.CurrentNetUp);

            netStopwatch.Restart();
            float maxDown = 0f;
            float maxUp = 0f;

            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    {
                        continue;
                    }

                    var stats = nic.GetIPStatistics();
                    long rx = stats.BytesReceived;
                    long tx = stats.BytesSent;

                    if (prevNetBytes.TryGetValue(nic.Id, out var prev))
                    {
                        float down = (float)Math.Max(0, (rx - prev.rx) / elapsed);
                        float up = (float)Math.Max(0, (tx - prev.tx) / elapsed);
                        if (down > maxDown) maxDown = down;
                        if (up > maxUp) maxUp = up;
                    }

                    prevNetBytes[nic.Id] = (rx, tx);
                }
            }
            catch
            {
                // Ignore transient adapter enumeration errors.
            }

            return (maxDown, maxUp);
        }

        #region public helpers

        public static async Task<float> GetCPUUsage()
        {
            try
            {
                using (PerformanceCounter cpuCounter =
                    new PerformanceCounter("Processor", "% Processor Time", "_Total"))
                {
                    _ = cpuCounter.NextValue();
                    await Task.Delay(1000);
                    return cpuCounter.NextValue();
                }
            }
            catch
            {
                return 0f;
            }
        }

        public static float GetMemoryUsage()
        {
            try
            {
                using (PerformanceCounter memCounter =
                    new PerformanceCounter("Memory", "Available MBytes"))
                {
                    return memCounter.NextValue();
                }
            }
            catch
            {
                return 0f;
            }
        }

        //ref: https://stackoverflow.com/questions/56830434/c-sharp-get-total-usage-of-gpu-in-percentage
        public static async Task<float> GetGPUUsage()
        {
            var gpuCounters = new List<PerformanceCounter>();
            var result = 0f;
            try
            {
                var category = new PerformanceCounterCategory("GPU Engine");
                var counterNames = category.GetInstanceNames();

                foreach (string counterName in counterNames)
                {
                    if (counterName.EndsWith("engtype_3D"))
                    {
                        foreach (PerformanceCounter counter in category.GetCounters(counterName))
                        {
                            if (counter.CounterName == "Utilization Percentage")
                            {
                                gpuCounters.Add(counter);
                            }
                        }
                    }
                }

                gpuCounters.ForEach(x =>
                {
                    _ = x.NextValue();
                });
                await Task.Delay(1000);
                gpuCounters.ForEach(x =>
                {
                    result += x.NextValue();
                });
            }
            catch
            {
                result = 0f;
            }
            finally
            {
                gpuCounters.ForEach(x =>
                {
                    x?.Dispose();
                });
            }
            return result;
        }

        public static async Task<Tuple<float, float>> GetNetworkUsage(string networkCard)
        {
            try
            {
                using (var netDown = new PerformanceCounter("Network Interface",
                                                   "Bytes Received/sec", networkCard))
                {
                    using (var netUp = new PerformanceCounter("Network Interface",
                                                        "Bytes Sent/sec", networkCard))
                    {
                        _ = netDown.NextValue();
                        _ = netUp.NextValue();
                        await Task.Delay(1000);
                        return Tuple.Create(netDown.NextValue(), netUp.NextValue());
                    }
                }
            }
            catch
            {
                return Tuple.Create(0f, 0f);
            }
        }

        public static List<string> GetNetworkCards()
        {
            var result = new List<string>();
            try
            {
                var category = new PerformanceCounterCategory("Network Interface");
                result.AddRange(category.GetInstanceNames());
            }
            catch { }
            return result;
        }

        #endregion // public regions
    }
}
