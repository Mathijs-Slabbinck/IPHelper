using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IPHelper.Core.Classes
{
    class IPv4
    {
        string ip;

        public IPv4(string ip)
        {
            IP = ip; // validation happens in the property setter
        }

        public string IP
        {
            get { return ip; }
            set
            {
                if (IPHelperService.IsValidIPv4(value))
                    ip = value;
                else
                    throw new ArgumentException("Invalid IPv4 address format.");
            }
        }
    }
}
