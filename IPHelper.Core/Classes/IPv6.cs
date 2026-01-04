using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IPHelper.Core.Interfaces;

namespace IPHelper.Core.Classes
{
    class IPv6 : IP
    {
        string ip;

        public IPv6(string ip)
        {
            IP = ip; // validation happens in the property setter
        }

        public string IP
        {
            get { return ip; }
            set
            {
                if (IPHelperService.IsValidIPv6(value))
                    ip = value;
                else
                    throw new ArgumentException("Invalid IPv6 address format.");
            }
        }
    }
}
