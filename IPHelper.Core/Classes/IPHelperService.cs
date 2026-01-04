using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using IPHelper.Core.Enums;
using System.Numerics;

namespace IPHelper.Core.Classes
{
    public static class IPHelperService
    {
        public static IPTypes WhichIpType(string ip)
        {
            if(IsValidIPv4(ip))         return IPTypes.IPv4;
            else if(IsValidIPv6(ip))    return IPTypes.IPv6;
            else                        return IPTypes.Invalid;
        }

        public static bool IsValidIPv4(string ip)
        {
            if (string.IsNullOrEmpty(ip))
                return false;

            string[] ipAsArray = ip.Split(".");

            if (ipAsArray.Length != 4)
                return false;

            foreach (string ipBlock in ipAsArray)
            {
                if (string.IsNullOrEmpty(ipBlock) || ipBlock.Length > 3 || !int.TryParse(ipBlock, out int num) || num < 0 || num > 255)
                    return false;

                // Reject leading zeros unless the octet is exactly "0"
                if (ipBlock.Length > 1 && ipBlock.StartsWith("0"))
                    return false;
            }

            return true;
        }
        internal static bool IsValidIPv6(string ip)
        {
            if (string.IsNullOrEmpty(ip)) return false;

            int zoneIndex = ip.IndexOf('%');
            if (zoneIndex > 0) ip = ip.Substring(0, zoneIndex);

            if (ip.StartsWith("::ffff:"))
                return IsValidIPv4(ip.Substring(7));

            string[] ipBlocks = ip.Split(':');
            if (ipBlocks.Length < 1 || ipBlocks.Length > 9) return false;

            int emptyBlocks = 0;
            foreach (string block in ipBlocks)
            {
                if (string.IsNullOrWhiteSpace(block))
                {
                    emptyBlocks++;
                    if (emptyBlocks > 1) return false;
                    continue;
                }
                if (block.Length > 4 || block.Length < 1) return false;
                if (!IsValidHexBlock(block)) return false;
            }

            // FIXED: Correct expansion math
            int nonEmptyCount = ipBlocks.Length - emptyBlocks;
            int expandedCount = nonEmptyCount + (emptyBlocks == 0 ? 0 : 8 - nonEmptyCount);
            return expandedCount == 8;
        }

        private static bool IsValidHexBlock(string block)
        {
            foreach (char c in block)
            {
                if (!((c >= '0' && c <= '9') ||
                      (c >= 'a' && c <= 'f') ||
                      (c >= 'A' && c <= 'F')))
                    return false;
            }

            // Value <= 0xFFFF (65535)
            if (int.TryParse(block, System.Globalization.NumberStyles.HexNumber, null, out int value))
                return value <= 0xFFFF;

            return false;
        }

        public static bool IsCompressedIPv6(string ip)
        {
            if (string.IsNullOrEmpty(ip) || !IsValidIPv6(ip))
                throw new ArgumentException("Invalid IPv6 address.");

            // Remove zone
            int zoneIndex = ip.IndexOf('%');
            string cleanIp = zoneIndex > 0 ? ip.Substring(0, zoneIndex) : ip;

            if (cleanIp.StartsWith("::ffff:"))
                return false;  // IPv4-mapped = expanded

            string[] blocks = cleanIp.Split(':');

            // Compressed = contains :: (empty block after split)
            foreach (string block in blocks)
            {
                if (string.IsNullOrWhiteSpace(block))
                    return true;  // Found :: compression
            }

            return false;  // No :: = expanded/full
        }

        public static bool IsValidSubnetMask(string mask)
        {
            string[] parts = mask.Split('.');
            if (parts.Length != 4) return false;

            bool seenZero = false;
            foreach (string part in parts)
            {
                if (part.Length > 3 || !int.TryParse(part, out int num) || num < 0 || num > 255)
                    return false;

                byte b = (byte)num;
                for (int i = 7; i >= 0; i--)
                {
                    bool bit = (b & (1 << i)) != 0;
                    if (seenZero && bit) return false;  // Gap detected!
                    if (!bit) seenZero = true;
                }
            }
            return true;
        }

        public static int MaskToCidr(string mask)
        {
            string[] parts = mask.Split('.');
            int cidr = 0;
            foreach (string part in parts)
                cidr += CountBits((byte)int.Parse(part));
            return cidr;
        }

        private static int CountBits(byte b)
        {
            int count = 0;
            while (b != 0)
            {
                count += b & 1;
                b >>= 1;
            }
            return count;
        }

        public static string CidrToMask(int cidr)
        {
            if (cidr < 0 || cidr > 32)
                throw new ArgumentException("CIDR must be 0-32 for IPv4");

            byte[] mask = new byte[4];

            for (int i = 0; i < cidr; i++)
            {
                int octetIndex = i / 8;
                int bitIndex = 7 - (i % 8);  // MSB first
                mask[octetIndex] |= (byte)(1 << bitIndex);
            }

            return $"{mask[0]}.{mask[1]}.{mask[2]}.{mask[3]}";
        }

        public static bool AreInSameSubnet(string ip1, int cidr1, string ip2, int cidr2)
        {
            if (!IPAddress.TryParse(ip1, out IPAddress addr1) ||
                !IPAddress.TryParse(ip2, out IPAddress addr2))
                throw new ArgumentException("Invalid IP format.");

            if (cidr1 < 0 || cidr1 > 32 || cidr2 < 0 || cidr2 > 32)
                throw new ArgumentException("CIDR must be 0-32.");

            byte[] bytes1 = addr1.GetAddressBytes();
            byte[] bytes2 = addr2.GetAddressBytes();

            int commonCidr = Math.Min(cidr1, cidr2);
            uint mask = 0xFFFFFFFFu << (32 - commonCidr);

            uint ip1Int = BitConverter.ToUInt32(bytes1.Reverse().ToArray(), 0);
            uint ip2Int = BitConverter.ToUInt32(bytes2.Reverse().ToArray(), 0);

            return (ip1Int & mask) == (ip2Int & mask);
        }

        public static string CompressIPv6(string ipv6)
        {
            if (string.IsNullOrEmpty(ipv6))
                throw new ArgumentException("Input IPv6 address cannot be null or empty.");

            if (!IPAddress.TryParse(ipv6, out IPAddress addr) || addr.AddressFamily != AddressFamily.InterNetworkV6)
                throw new ArgumentException("Invalid IPv6 address format.");

            if (ipv6.Contains("::"))
                return ipv6;

            byte[] bytes = addr.GetAddressBytes();
            ushort[] groups = new ushort[8];
            for (int i = 0; i < 8; i++)
                groups[i] = (ushort)((bytes[i * 2] << 8) | bytes[i * 2 + 1]);

            // Find longest zero sequence (leftmost tiebreaker)
            int bestStart = -1, bestLen = 0;
            int currStart = -1;
            for (int i = 0; i <= 8; i++)
            {
                if (i < 8 && groups[i] == 0)
                {
                    if (currStart < 0) currStart = i;
                }
                else
                {
                    int len = (currStart >= 0) ? i - currStart : 0;
                    if (len > bestLen)
                    {
                        bestStart = currStart;
                        bestLen = len;
                    }
                    currStart = -1;
                }
            }

            // Build sequentially
            var result = new StringBuilder();
            bool needsColon = false;
            for (int i = 0; i < 8; i++)
            {
                if (i == bestStart && bestLen > 1)
                {
                    result.Append("::");
                    needsColon = false;  // Reset after ::
                    i += bestLen - 1;    // Skip remaining zeros
                    continue;
                }

                if (needsColon)
                    result.Append(":");

                string hex = groups[i].ToString("X").TrimStart('0');
                if (string.IsNullOrEmpty(hex)) hex = "0";
                result.Append(hex.ToUpper());
                needsColon = true;
            }

            return result.ToString();
        }

        public static string GetNodeId(string ipAddress, int prefixLength)
        {
            var ip = System.Net.IPAddress.Parse(ipAddress);
            byte[] bytes = ip.GetAddressBytes();

            if (bytes.Length != 16)
            {
                throw new ArgumentException("Must be a valid IPv6 address");
            }

            // Calculate number of complete hextets (16-bit segments) to keep
            int hextetsToKeep = prefixLength / 8;
            int bytesToKeep = hextetsToKeep * 2; // Each hextet is 2 bytes

            // Zero out remaining bytes
            for (int i = bytesToKeep; i < bytes.Length; i++)
            {
                bytes[i] = 0;
            }

            // Build the output string with exactly the number of hextets we want
            var hextets = new List<string>();
            for (int i = 0; i < hextetsToKeep; i++)
            {
                int hextetValue = (bytes[i * 2] << 8) | bytes[i * 2 + 1];
                hextets.Add(hextetValue.ToString("x"));
            }

            return string.Join(":", hextets);
        }

        public static string ExpandIPv6(string shortIp)
        {
            if (string.IsNullOrEmpty(shortIp)) return shortIp;

            if (!IsCompressedIPv6(shortIp))
                return shortIp;  // Already full

            // Remove zone ID
            int zoneIndex = shortIp.IndexOf('%');
            string cleanIp = zoneIndex > 0 ? shortIp.Substring(0, zoneIndex) : shortIp;

            if (cleanIp.StartsWith("::ffff:"))
                return shortIp;  // IPv4-mapped stays as-is

            string[] blocks = cleanIp.Split(':');
            if (blocks.Length > 8) return shortIp;  // Invalid

            var fullBlocks = new List<string>(8);

            int emptyStart = -1;
            for (int i = 0; i < blocks.Length; i++)
            {
                string block = blocks[i].Trim();
                if (string.IsNullOrEmpty(block))
                {
                    if (emptyStart == -1) emptyStart = fullBlocks.Count;
                    continue;
                }

                // Pad to 4 hex digits
                string padded = block.PadLeft(4, '0').ToUpper();
                fullBlocks.Add(padded);
            }

            // Expand :: to fill remaining slots
            if (emptyStart != -1)
            {
                int currentCount = fullBlocks.Count;
                int zerosNeeded = 8 - currentCount;

                for (int i = 0; i < zerosNeeded; i++)
                {
                    fullBlocks.Insert(emptyStart + i, "0000");
                }
            }
            else if (fullBlocks.Count < 8)
            {
                // Pad end with zeros if needed (rare malformed)
                while (fullBlocks.Count < 8)
                    fullBlocks.Add("0000");
            }

            // Join and append zone if present
            string full = string.Join(":", fullBlocks);
            return zoneIndex > 0 ? full + shortIp.Substring(zoneIndex) : full;
        }

    }
}
