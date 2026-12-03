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

            RPC.startRPC();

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
