using System;
using System.ComponentModel;
using System.Net;
using System.Runtime.InteropServices;

class Program
{
    static void Main()
    {
        Console.Write("Inserisci il percorso di rete (es. \\\\server\\share): ");
        string networkPath = Console.ReadLine();

        Console.Write("Nome utente: ");
        string userName = Console.ReadLine();
        Console.Write("Password: ");
        string password = ReadPassword();

        Console.Write("Dominio (lascia vuoto se non serve): ");
        string domain = Console.ReadLine();

        NetworkCredential credentials = new NetworkCredential(userName, password, domain);

        try
        {
            Console.WriteLine("Connessione in corso...");
            using (var connection = new NetworkConnection(networkPath, credentials))
            {
                Console.WriteLine("Connessione riuscita!");
            }
        }
        catch (Win32Exception ex)
        {
            Console.WriteLine($"Errore: {ex.Message} (Codice: {ex.NativeErrorCode})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore generico: {ex.Message}");
        }
        Console.WriteLine("premi pulsante per terminare...");

        Console.ReadKey();
    }

    static string ReadPassword()
    {
        string password = "";
        ConsoleKeyInfo key;

        do
        {
            key = Console.ReadKey(true);
            if (key.Key != ConsoleKey.Enter)
            {
                password += key.KeyChar;
                Console.Write("*"); // Nasconde i caratteri digitati
            }
        } while (key.Key != ConsoleKey.Enter);
        Console.WriteLine();

        return password;
    }
}

public class NetworkConnection : IDisposable
{
    private string _networkName;

    public NetworkConnection(string networkName, NetworkCredential credentials)
    {
        _networkName = networkName;

        var netResource = new NetResource
        {
            Scope = ResourceScope.GlobalNetwork,
            ResourceType = ResourceType.Disk,
            DisplayType = ResourceDisplayType.Share,
            RemoteName = networkName
        };

        var userName = string.IsNullOrEmpty(credentials.Domain)
            ? credentials.UserName
            : $@"{credentials.Domain}\{credentials.UserName}";

        int result = WNetAddConnection2(netResource, credentials.Password, userName, 0);

        if (result != 0)
        {
            throw new Win32Exception(result);
        }
    }

    public void Dispose()
    {
        WNetCancelConnection2(_networkName, 0, true);
    }

    [DllImport("mpr.dll")]
    private static extern int WNetAddConnection2(NetResource netResource, string password, string username, int flags);

    [DllImport("mpr.dll")]
    private static extern int WNetCancelConnection2(string name, int flags, bool force);
}

[StructLayout(LayoutKind.Sequential)]
public class NetResource
{
    public ResourceScope Scope;
    public ResourceType ResourceType;
    public ResourceDisplayType DisplayType;
    public int Usage;
    public string LocalName;
    public string RemoteName;
    public string Comment;
    public string Provider;
}

public enum ResourceScope : int
{
    Connected = 1,
    GlobalNetwork,
    Remembered,
    Recent,
    Context
}

public enum ResourceType : int
{
    Any = 0,
    Disk = 1,
    Print = 2,
    Reserved = 8,
}

public enum ResourceDisplayType : int
{
    Generic = 0x0,
    Domain = 0x01,
    Server = 0x02,
    Share = 0x03,
    File = 0x04,
    Group = 0x05,
    Network = 0x06,
    Root = 0x07,
    ShareAdmin = 0x08,
    Directory = 0x09,
    Tree = 0x0A,
    NdsContainer = 0x0B
}
