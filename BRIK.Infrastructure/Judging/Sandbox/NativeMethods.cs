using System;
using System.Runtime.ConstrainedExecution;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// kernel32 P/Invoke declarations for Windows Job Objects.
    /// Struct layouts mirror the helper in local-sandbox-smoke-test.ps1 (verified on Windows 11 x64);
    /// SIZE_T / ULONG_PTR fields are UIntPtr so the layout is correct on both x86 and x64.
    /// </summary>
    internal static class NativeMethods
    {
        internal const int JobObjectBasicUIRestrictions = 4;
        internal const int JobObjectExtendedLimitInformation = 9;

        internal const uint JOB_OBJECT_LIMIT_PROCESS_TIME = 0x00000002;
        internal const uint JOB_OBJECT_LIMIT_ACTIVE_PROCESS = 0x00000008;
        internal const uint JOB_OBJECT_LIMIT_PROCESS_MEMORY = 0x00000100;
        internal const uint JOB_OBJECT_LIMIT_DIE_ON_UNHANDLED_EXCEPTION = 0x00000400;
        internal const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000;

        internal const uint JOB_OBJECT_UILIMIT_HANDLES = 0x00000001;
        internal const uint JOB_OBJECT_UILIMIT_READCLIPBOARD = 0x00000002;
        internal const uint JOB_OBJECT_UILIMIT_WRITECLIPBOARD = 0x00000004;
        internal const uint JOB_OBJECT_UILIMIT_SYSTEMPARAMETERS = 0x00000008;
        internal const uint JOB_OBJECT_UILIMIT_DISPLAYSETTINGS = 0x00000010;
        internal const uint JOB_OBJECT_UILIMIT_GLOBALATOMS = 0x00000020;
        internal const uint JOB_OBJECT_UILIMIT_DESKTOP = 0x00000040;
        internal const uint JOB_OBJECT_UILIMIT_EXITWINDOWS = 0x00000080;

        /// <summary>JOBOBJECT_BASIC_UI_RESTRICTIONS: a single DWORD (4 bytes on x86 and x64).</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct JOBOBJECT_BASIC_UI_RESTRICTIONS
        {
            public uint UIRestrictionsClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern SafeJobHandle CreateJobObject(IntPtr jobAttributes, string name);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetInformationJobObject(
            SafeJobHandle job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool SetInformationJobObject(
            SafeJobHandle job, int infoClass, ref JOBOBJECT_BASIC_UI_RESTRICTIONS info, uint length);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool QueryInformationJobObject(
            SafeJobHandle job, int infoClass, out JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, uint length, IntPtr returnLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool AssignProcessToJobObject(SafeJobHandle job, IntPtr process);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool TerminateJobObject(SafeJobHandle job, uint exitCode);

        [DllImport("kernel32.dll", SetLastError = true)]
        [ReliabilityContract(Consistency.WillNotCorruptState, Cer.Success)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool CloseHandle(IntPtr handle);
    }

    /// <summary>
    /// Job handle wrapper. Using a SafeHandle guarantees the handle is closed (and, thanks to
    /// KILL_ON_JOB_CLOSE, every process in the job is killed) even if Dispose is never called.
    /// </summary>
    internal sealed class SafeJobHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        private SafeJobHandle()
            : base(true)
        {
        }

        protected override bool ReleaseHandle()
        {
            return NativeMethods.CloseHandle(handle);
        }
    }
}
