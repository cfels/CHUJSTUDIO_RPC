using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using DiscordRPC;
using DiscordRPC.Logging;

// this shit is half stolen but fixed

namespace CHUJSTUDIO_RPC
{
    public class RPC
    {
        public const string DISCORD_APP_ID = "1577734035319423086";

        public static DiscordRpcClient client;
        private static RichPresence presence;

        private static readonly Random random = new Random();

        private const long BPM_OFFSET = 0x11DA780;

        private static readonly string[] states =
        {
            "cooking...",
            "making da beats...",
            "creating smth...",
            "cooking up something...",
            "making noise pollution...",
            "still cooking...",
            "making unberable sounds...",
            "calling da kurt...",
            "boiling shit in the kettle...",
            "storking it!",
            "nuking palantir...",
            "summoning hubert...",
            "Pop smoke shit his pants...",
            "ts better than porn!",
            "ts peak!"
        };

        // WINAPI Shit
        private delegate bool EnumWindowsProc(
            IntPtr hWnd, IntPtr lParam
        );

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(
            EnumWindowsProc callback, IntPtr lParam
        );

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetWindowText(
            IntPtr hWnd, StringBuilder text, int maxCount
        );

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd, out uint processId
        );

        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(
            int access, bool inherit, int pid
        );

        [DllImport("kernel32.dll")]
        private static extern bool ReadProcessMemory(
            IntPtr process, IntPtr address, byte[] buffer, int size, out int read
        );

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        // get fl window name
        private static string GetFLWindowTitle()
        {
            HashSet<uint> pids = new HashSet<uint>();

            string[] processNames = { "FL", "FL64" };

            foreach (string name in processNames)
            {
                foreach (Process proc in Process.GetProcessesByName(name))
                {
                    using (proc)
                    {
                        pids.Add((uint)proc.Id);
                    }
                }
            }

            if (pids.Count == 0)
                return null;

            string foundTitle = null;

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd))
                    return true;

                GetWindowThreadProcessId(hWnd, out uint pid);

                if (!pids.Contains(pid))
                    return true;

                int length = GetWindowTextLength(hWnd);

                if (length == 0)
                    return true;

                StringBuilder title = new StringBuilder(length + 1);

                GetWindowText(hWnd, title, title.Capacity);

                string windowName = title.ToString();

                if (windowName.IndexOf(
                    "FL Studio",
                    StringComparison.OrdinalIgnoreCase
                ) >= 0)
                {
                    foundTitle = windowName;
                    return false;
                }

                return true;

            }, IntPtr.Zero);

            return foundTitle;
        }

        private static string GetProjectName(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
                return "Unsaved";

            int flIndex = title.IndexOf(
                "FL Studio",
                StringComparison.OrdinalIgnoreCase
            );

            int flSeparator = title.LastIndexOf(
                " - FL Studio",
                StringComparison.OrdinalIgnoreCase
            );

            if (flSeparator > 0)
                return title.Substring(0, flSeparator).Trim();

            int flpIndex = title.IndexOf(
                ".flp",
                StringComparison.OrdinalIgnoreCase
            );

            if (flpIndex >= 0)
            {
                int separator = title.LastIndexOf(
                    " - ",
                    flpIndex,
                    StringComparison.Ordinal
                );

                if (separator >= 0)
                    return title.Substring(
                        separator + 3,
                        flpIndex + 4 - separator - 3
                    ).Trim();

                return title.Substring(0, flpIndex + 4).Trim();
            }

            if (flIndex >= 0)
            {
                int separator = title.IndexOf(
                    " - ",
                    flIndex,
                    StringComparison.Ordinal
                );

                if (separator >= 0)
                    return title.Substring(separator + 3).Trim();

                return "Unsaved";
            }

            return title.Trim();
        }

        private static float ReadLiveBpm()
        {
            Process[] procs = null;

            try
            {
                procs = Process.GetProcessesByName("FL64");

                if (procs.Length == 0)
                {
                    Console.WriteLine("bpm: no FL64 process");
                    return 0f;
                }

                long moduleBase = 0;

                foreach (ProcessModule m in procs[0].Modules)
                {
                    if (string.Equals(
                        m.ModuleName,
                        "FLEngine_x64.dll",
                        StringComparison.OrdinalIgnoreCase
                    ))
                    {
                        moduleBase = m.BaseAddress.ToInt64();
                        break;
                    }
                }

                if (moduleBase == 0)
                {
                    Console.WriteLine("bpm: FLEngine_x64.dll not found");
                    return 0f;
                }

                IntPtr h = OpenProcess(0x0010 | 0x0400, false, procs[0].Id);

                if (h == IntPtr.Zero)
                {
                    Console.WriteLine("bpm: OpenProcess failed (admin?)");
                    return 0f;
                }

                try
                {
                    byte[] buf = new byte[4];
                    int read;

                    if (!ReadProcessMemory(
                        h, new IntPtr(moduleBase + BPM_OFFSET), buf, 4, out read
                    ) || read != 4)
                    {
                        Console.WriteLine("bpm: ReadProcessMemory failed");
                        return 0f;
                    }

                    float bpm = BitConverter.ToSingle(buf, 0);
                    Console.WriteLine("bpm: read value = " + bpm);

                    return (bpm > 10f && bpm < 1000f)
                        ? (float)Math.Round(bpm, 2)
                        : 0f;
                }
                finally
                {
                    CloseHandle(h);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("bpm: " + ex.GetType().Name + ": " + ex.Message);
                return 0f;
            }
            finally
            {
                if (procs != null)
                {
                    foreach (Process p in procs)
                        p.Dispose();
                }
            }
        }

        // init rpc
        public static void startRPC()
        {
            Console.ForegroundColor
            = ConsoleColor.Red;

            Console.WriteLine("ESC to exit! obv isn't it?", Console.ForegroundColor);

            client = new DiscordRpcClient(DISCORD_APP_ID);

            client.SkipIdenticalPresence = true;

            client.Logger = new ConsoleLogger(
                LogLevel.Info, true
            );

            client.OnReady += (sender, e) =>
            {
                Console.WriteLine(
                    "Connected to Discord: {0}",
                    e.User.Username
                );

                Console.WriteLine(
                    "Avatar: {0}",
                    e.User.GetAvatarURL(User.AvatarFormat.WebP)
                );
            };

            // presence
            presence = new RichPresence()
            {
                Details = "CHUJS STUDIoFGDKJFGDJK",
                State = "gdfjhfghjkfg",
                Assets = new Assets()
                {
                    LargeImageKey = "image_large",
                    LargeImageText = "CHUJSTDUIO",
                    SmallImageKey = "image_small"
                },
                Buttons = new Button[]
                {
                    new Button()
                    {
                        Label = "moxiu.vacpro.fyi",
                        Url = "https://moxiu.vacpro.fyi"
                    }
                }
            };

            Console.ForegroundColor = ConsoleColor.Green;
            // specify fl process
            Process[] fl64 = Process.GetProcessesByName("FL64");

            if (fl64.Length > 0)
            {
                Console.ForegroundColor
            = ConsoleColor.Green;

                Console.WriteLine("fl64 is running!", Console.ForegroundColor);
                client.Initialize();
            }
            else
            {
                
                Console.ForegroundColor
            = ConsoleColor.Red;

                Console.WriteLine("fl64 is not running", Console.ForegroundColor);
                Console.WriteLine("tip: try running it!", Console.ForegroundColor);
            }

            bool wasRunning = false;
            DateTime? flStart = null;
            string lastProject = null;
            float lastBpm = 0f;
            string currentState = null;
            DateTime lastStateChange = DateTime.UtcNow;

            // monitor loop
            while (true)
            {
                string windowTitle = GetFLWindowTitle();

                if (!string.IsNullOrEmpty(windowTitle))
                {
                    string project = GetProjectName(windowTitle);
                    float bpm = ReadLiveBpm();

                    if (!wasRunning)
                    {
                        flStart = DateTime.UtcNow;
                        currentState = states[random.Next(states.Length)];
                        lastStateChange = DateTime.UtcNow;
                    }

                    bool rotateState = (DateTime.UtcNow - lastStateChange).TotalSeconds >= 3;

                    if (rotateState)
                    {
                        currentState = states[random.Next(states.Length)];
                        lastStateChange = DateTime.UtcNow;
                    }

                    if (!wasRunning || project != lastProject || bpm != lastBpm || rotateState)
                    {
                        presence.Details = "Working on: " + project
                            + (bpm > 0f
                                ? " | " + bpm.ToString("0.##",
                                    System.Globalization.CultureInfo.InvariantCulture) + " BPM"
                                : "");
                        presence.State = currentState == "storking it!"
                            ? currentState + " \U0001F346"
                            : currentState;
                        presence.Timestamps = new Timestamps(flStart.Value);
                        client.SetPresence(presence);

                        lastProject = project;
                        lastBpm = bpm;

                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.WriteLine("detected FL project: " + project);
                    }

                    wasRunning = true;
                }
                else if (wasRunning)
                {
                    client.ClearPresence();
                    wasRunning = false;
                    flStart = null;
                    lastProject = null;
                    lastBpm = 0f;

                    Console.WriteLine("FL closed.");
                }

                // Exit (your existing code stays below this, untouched)
                if (Console.KeyAvailable &&
                    Console.ReadKey(true).Key == ConsoleKey.Escape)
                {
                    break;
                }

                Thread.Sleep(3000);
            }

            // Cleanup
            client.ClearPresence();
            client.Dispose();

            Console.ForegroundColor = ConsoleColor.Red;

            Console.WriteLine("Presence stopped", Console.ForegroundColor);

            // final exit
            System.Threading.Thread.Sleep(200);
            System.Environment.Exit(0);
        }
    }
}