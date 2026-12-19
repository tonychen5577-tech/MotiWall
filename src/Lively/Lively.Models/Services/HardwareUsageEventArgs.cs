using System;

namespace Lively.Models.Services
{
    public class HardwareUsageEventArgs : EventArgs
    {
        /// <summary>
        /// Primary cpu name.
        /// </summary>
        public string NameCpu { get; set; }
        /// <summary>
        /// Primary gpu name.
        /// </summary>
        public string NameGpu { get; set; }
        /// <summary>
        /// Cpu usage % similar to taskmanager (Processor Time.)
        /// </summary>
        public string NameNetCard { get; set; }
        /// <summary>
        /// Current total cpu usage %.
        /// </summary>
        public float CurrentCpu { get; set; }
        /// <summary>
        /// Gpu usage % similar to taskmanager (GPU 3D Engine.)
        /// </summary>
        public float CurrentGpu3D { get; set; }
        /// <summary>
        /// Free memory in Megabytes.
        /// </summary>
        public float CurrentRamAvail { get; set; }
        /// <summary>
        /// Network download speed (Bytes/Sec)
        /// </summary>
        public float CurrentNetDown { get; set; }
        /// <summary>
        /// Network upload speed (Bytes/Sec)
        /// </summary>
        public float CurrentNetUp { get; set; }
        /// <summary>
        /// Full system ram amount (MegaBytes)
        /// </summary>
        public long TotalRam { get; set; }
        /// <summary>
        /// Disk read speed (Bytes/Sec)
        /// </summary>
        public float CurrentDiskRead { get; set; }
        /// <summary>
        /// Disk write speed (Bytes/Sec)
        /// </summary>
        public float CurrentDiskWrite { get; set; }
        /// <summary>
        /// Free space summary for fixed drives (e.g. "C: 120G | D: 450G")
        /// </summary>
        public string DiskSummary { get; set; }
        /// <summary>
        /// Best-effort CPU thermal zone temperature in Celsius (0 if unavailable).
        /// </summary>
        public float CurrentCpuTemp { get; set; }
        /// <summary>
        /// Best-effort GPU temperature in Celsius (0 if unavailable).
        /// </summary>
        public float CurrentGpuTemp { get; set; }
        /// <summary>
        /// Best-effort Disk temperature in Celsius (0 if unavailable).
        /// </summary>
        public float CurrentDiskTemp { get; set; }
        /// <summary>
        /// Best-effort RAM temperature in Celsius (0 if unavailable).
        /// </summary>
        public float CurrentRamTemp { get; set; }
        /// <summary>
        /// Comma-separated active engineering/simulation/build process names.
        /// </summary>
        public string ActiveEngProcesses { get; set; }
    }
}
