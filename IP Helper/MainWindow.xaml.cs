using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using IPHelper.Core.Classes;
using IPHelper.Core.Enums;

namespace IP_Helper;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void BtnIpInfo_Click(object sender, RoutedEventArgs e)
    {
        ResetOutputFields();

        string ip = txbIpInfo.Text.Trim();

        if (string.IsNullOrEmpty(ip))
        {
            MessageBox.Show("Can't submit with an empty input field!");
        }

        IPTypes iPType = IPHelperService.WhichIpType(ip);

        switch (iPType)
        {
            case IPTypes.Invalid:
                lblIsValidIp.Content = "invalid";
                lblIsValidIp.Foreground = new SolidColorBrush(Colors.Red);
                lblIPType.Content = "N/A";
                lblIPType.Foreground = new SolidColorBrush(Colors.Red);
                lblIsValidSubnetMask.Content = "N/A";
                lblIsValidSubnetMask.Foreground = new SolidColorBrush(Colors.Red);
                lblCIDRNotation.Content = "N/A";
                lblCIDRNotation.Foreground = new SolidColorBrush(Colors.Red);
                lblShortIPv6.Text = "N/A";
                lblShortIPv6.Foreground = new SolidColorBrush(Colors.Red);
                return;
            case IPTypes.IPv4:
                lblIsValidIp.Content = "valid";
                lblIsValidIp.Foreground = new SolidColorBrush(Colors.Green);
                lblIPType.Content = "IPv4";
                lblIsValidSubnetMask.Content = IPHelperService.IsValidSubnetMask(ip) ? "valid" : "invalid";
                lblCIDRNotation.Content = IPHelperService.MaskToCidr(ip);
                lblShortIPv6.Text = "N/A (IPv4)";
                return;
            case IPTypes.IPv6:
                string notationType = IPHelperService.IsCompressedIPv6(ip) ? "short" : "full";

                lblIsValidIp.Content = "valid";
                lblIsValidIp.Foreground = new SolidColorBrush(Colors.Green);
                lblIPType.Content = $"IPv6 ({notationType})";
                lblIsValidSubnetMask.Content = IPHelperService.IsValidSubnetMask(ip) ? "valid" : "invalid";
                lblCIDRNotation.Content = "N/A (IPv6)";
                if(notationType == "full")
                    lblShortIPv6.Text = IPHelperService.CompressIPv6(ip);
                if (notationType == "short")
                    lblShortIPv6.Text = IPHelperService.ExpandIPv6(ip);
                if(!string.IsNullOrEmpty(txbIpPrefix.Text.Trim()))
                {
                    bool successfull = int.TryParse(txbIpPrefix.Text.Trim(), out int parsedPrefix);
                    if(successfull)
                        lblNodeId.Text = IPHelperService.GetNodeId(ip, parsedPrefix);
                    else
                        throw new Exception("The provided prefix is not valid!");
                }
                return;
            default:
                throw new UnreachableException("This ip type state is invalid and should never be possible!");
        }
    }

    private void ResetOutputFields()
    {
        lblIsValidIp.Content = "???";
        lblIsValidIp.Foreground = new SolidColorBrush(Colors.Black);
        lblIPType.Content = "???";
        lblIPType.Foreground = new SolidColorBrush(Colors.Black);
        lblIsValidSubnetMask.Content = "???";
        lblIsValidSubnetMask.Foreground = new SolidColorBrush(Colors.Black);
        lblCIDRNotation.Content = "???";
        lblCIDRNotation.Foreground = new SolidColorBrush(Colors.Black);
        lblShortIPv6.Text = "???";
        lblNodeId.Text = "???";
        lblNodeId.Foreground = new SolidColorBrush(Colors.Black);
    }

    private void BtnCIDRInfo_Click(object sender, RoutedEventArgs e)
    {
        string cidrInput = txbCIDRInfo.Text.Trim();
        if (string.IsNullOrEmpty(cidrInput))
        {
            MessageBox.Show("Can't submit with an empty input field!");
            return;
        }

        bool succes = int.TryParse(cidrInput, out int result);
        
        if (!succes || result < 0 || result > 32)
        {
            MessageBox.Show($"CIDR notation must be a valid integer between 0 and 32 (for IPv4){Environment.NewLine}(or 0 and 128 (for IPv6 (not supported))).");
            return;
        }

        string subnetMask = IPHelperService.CidrToMask(result);

        IPTypes iPType = IPHelperService.WhichIpType(subnetMask);

        switch (iPType)
        {
            case IPTypes.Invalid:
                lblMaskNotation.Text = "N/A (invalid CIDR notation)";
                lblMaskNotation.Foreground = new SolidColorBrush(Colors.Red);
                break;
            case IPTypes.IPv4:
                lblMaskNotation.Text = subnetMask ?? "N/A (invalid CIDR notation)";
                break;
                // this should never be possible
            case IPTypes.IPv6:
                lblMaskNotation.Text = subnetMask ?? "N/A (IPv6)";
                break;
                // this should never be possible
            default:
                throw new UnreachableException("This ip type state is invalid and should never be possible!");
        }
    }

    private void BtnSameAddress_Click(object sender, RoutedEventArgs e)
    {
        string ip1 = txbIPv4Adress1.Text.Trim();
        string ip2 = txbIPv4Adress2.Text.Trim();
        string cidr1 = txbSubnetCidr1.Text.Trim();
        string cidr2 = txbSubnetCidr2.Text.Trim();

        if (!IPHelperService.IsValidIPv4(ip1) && IPHelperService.IsValidIPv4(ip2))
        {
            MessageBox.Show("IP 1 is invalid!");
            return;
        }
        else if (IPHelperService.IsValidIPv4(ip1) && !IPHelperService.IsValidIPv4(ip2))
        {
            MessageBox.Show("IP 2 is invalid!");
            return;
        }
        else if (!IPHelperService.IsValidIPv4(ip1) && !IPHelperService.IsValidIPv4(ip2))
        {
            MessageBox.Show("Both IPs are invalid!");
            return;
        }

        if (!int.TryParse(cidr1, out int cidrValue1) || cidrValue1 < 0 || cidrValue1 > 32)
        {
            MessageBox.Show("CIDR 1 is invalid!");
            return;
        }
        
        if (!int.TryParse(cidr2, out int cidrValue2) || cidrValue2 < 0 || cidrValue2 > 32)
        {
            MessageBox.Show("CIDR 2 is invalid!");
            return;
        }

        bool sameSubnet = IPHelperService.AreInSameSubnet(ip1, cidrValue1, ip2, cidrValue2);
        if (sameSubnet)
        {
            lblSameLogicalNetwork.Content = "Yes";
            lblSameLogicalNetwork.Foreground = new SolidColorBrush(Colors.Green);
        }
        else
        {
            lblSameLogicalNetwork.Content = "No";
            lblSameLogicalNetwork.Foreground = new SolidColorBrush(Colors.Red);
        }
    }
}
