using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Windows Job Object that confines untrusted user processes: memory cap, active-process cap
    /// (no child processes), CPU backstop, no crash dialogs, and kill-everything when the handle closes
    /// (so a crashed worker never leaves orphaned user processes behind).
    /// </summary>
    internal sealed class JobObject : IDisposable
    {
        internal const uint LimitFlags =
            NativeMethods.JOB_OBJECT_LIMIT_PROCESS_TIME
            | NativeMethods.JOB_OBJECT_LIMIT_ACTIVE_PROCESS
            | NativeMethods.JOB_OBJECT_LIMIT_PROCESS_MEMORY
            | NativeMethods.JOB_OBJECT_LIMIT_DIE_ON_UNHANDLED_EXCEPTION
            | NativeMethods.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;

        /// <summary>
        /// T17-M3: user code may not touch anything outside the job through USER/GDI: no handles of windows
        /// outside the job, no clipboard, no SystemParametersInfo / display settings, no global atoms,
        /// no desktop switching/creation, no ExitWindows. All flags verified with python, g++ (cc1plus, as, ld),
        /// csc and main.exe in the Category=Judge tests.
        /// </summary>
        internal const uint UiRestrictions =
            NativeMethods.JOB_OBJECT_UILIMIT_HANDLES
            | NativeMethods.JOB_OBJECT_UILIMIT_READCLIPBOARD
            | NativeMethods.JOB_OBJECT_UILIMIT_WRITECLIPBOARD
            | NativeMethods.JOB_OBJECT_UILIMIT_SYSTEMPARAMETERS
            | NativeMethods.JOB_OBJECT_UILIMIT_DISPLAYSETTINGS
            | NativeMethods.JOB_OBJECT_UILIMIT_GLOBALATOMS
            | NativeMethods.JOB_OBJECT_UILIMIT_DESKTOP
            | NativeMethods.JOB_OBJECT_UILIMIT_EXITWINDOWS;

        /// <summary>Exit code given to processes killed by <see cref="Terminate"/>.</summary>
        internal const uint TerminatedExitCode = 0xC0DE;

        private static readonly uint InfoSize =
            (uint)Marshal.SizeOf(typeof(NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION));

        private static readonly uint UiInfoSize =
            (uint)Marshal.SizeOf(typeof(NativeMethods.JOBOBJECT_BASIC_UI_RESTRICTIONS));

        private readonly SafeJobHandle _handle;

        public JobObject(JobLimits limits)
        {
            if (limits == null)
            {
                throw new ArgumentNullException("limits");
            }

            _handle = NativeMethods.CreateJobObject(IntPtr.Zero, null);
            if (_handle.IsInvalid)
            {
                var error = Marshal.GetLastWin32Error();
                _handle.Dispose();
                throw new Win32Exception(error);
            }

            var info = new NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
            info.BasicLimitInformation.LimitFlags = LimitFlags;
            info.BasicLimitInformation.ActiveProcessLimit = (uint)limits.ActiveProcesses;
            info.BasicLimitInformation.PerProcessUserTimeLimit = (long)limits.CpuTimeMs * 10000L; // 100-ns units
            info.ProcessMemoryLimit = new UIntPtr((ulong)limits.MemoryBytes);

            if (!NativeMethods.SetInformationJobObject(
                    _handle, NativeMethods.JobObjectExtendedLimitInformation, ref info, InfoSize))
            {
                var error = Marshal.GetLastWin32Error();
                _handle.Dispose();
                throw new Win32Exception(error);
            }

            var ui = new NativeMethods.JOBOBJECT_BASIC_UI_RESTRICTIONS { UIRestrictionsClass = UiRestrictions };
            if (!NativeMethods.SetInformationJobObject(
                    _handle, NativeMethods.JobObjectBasicUIRestrictions, ref ui, UiInfoSize))
            {
                var error = Marshal.GetLastWin32Error();
                _handle.Dispose();
                throw new Win32Exception(error);
            }
        }

        /// <summary>
        /// Puts the process into the job. Must be called IMMEDIATELY after Process.Start: limits only
        /// apply from this point on (see SKILL.md "Hạn chế" for the remaining micro-second window).
        /// </summary>
        public void Assign(Process process)
        {
            if (process == null)
            {
                throw new ArgumentNullException("process");
            }

            ThrowIfDisposed();
            if (!NativeMethods.AssignProcessToJobObject(_handle, process.Handle))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        /// <summary>
        /// Kills every process in the job (the whole tree, unlike Process.Kill on .NET Framework).
        /// Returns false if the OS call failed; callers should fall back to Process.Kill.
        /// </summary>
        public bool Terminate()
        {
            ThrowIfDisposed();
            return NativeMethods.TerminateJobObject(_handle, TerminatedExitCode);
        }

        /// <summary>Peak committed memory of any process ever in the job; 0 if it cannot be queried.</summary>
        public long PeakProcessMemoryBytes
        {
            get
            {
                ThrowIfDisposed();
                NativeMethods.JOBOBJECT_EXTENDED_LIMIT_INFORMATION info;
                if (!NativeMethods.QueryInformationJobObject(
                        _handle, NativeMethods.JobObjectExtendedLimitInformation, out info, InfoSize, IntPtr.Zero))
                {
                    return 0;
                }

                return (long)info.PeakProcessMemoryUsed.ToUInt64();
            }
        }

        public bool IsDisposed
        {
            get { return _handle.IsClosed; }
        }

        /// <summary>Closes the handle; KILL_ON_JOB_CLOSE kills any process still in the job. Idempotent.</summary>
        public void Dispose()
        {
            _handle.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_handle.IsClosed)
            {
                throw new ObjectDisposedException("JobObject");
            }
        }
    }
}
