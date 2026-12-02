using System;
using System.Threading;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CHUJSTUDIO_RPC
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // specify fl process
            Process[] fl64 = Process.GetProcessesByName("FL64");

            Console.ForegroundColor =
            ConsoleColor.Magenta;

            Console.WriteLine(@"
 ______   __            ______     ______   ______    
/\  ___\ /\ \          /\  == \   /\  == \ /\  ___\   
\ \  __\ \ \ \____     \ \  __<   \ \  _-/ \ \ \____  
 \ \_\    \ \_____\     \ \_\ \_\  \ \_\    \ \_____\ 
  \/_/     \/_____/      \/_/ /_/   \/_/     \/_____/ 

                                             made by moxiu -- https://moxiu.vacpro.fyi
", Console.ForegroundColor);

            if (fl64.Length > 0)
            {
                Console.ForegroundColor
            = ConsoleColor.Green;

                Console.WriteLine("fl64 is running!", Console.ForegroundColor);
                RPC.startRPC();
                // do checking later
                Console.WriteLine("RPC is up");
            }
            else
            {
                Console.ForegroundColor
            = ConsoleColor.Red;

                Console.WriteLine("fl64 is not running", Console.ForegroundColor);
                // do checking later
                Console.WriteLine("tip: try running it!", Console.ForegroundColor);
            }

            // prevent from closing until enter
            StringAddString s = new StringAddString();
            Console.Read();
        }
    }

    internal class StringAddString
    {
        // just for keeping term open
    }
}
