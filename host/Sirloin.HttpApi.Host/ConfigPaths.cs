using System;
using System.IO;

namespace Sirloin;

public static class ConfigPaths
{
    public static void UseDevelopmentDirectory(string contentRootPath)
    {
        var configBase = Path.Combine(contentRootPath, ".local");
        SecertsPath = Path.Combine(configBase, "appsettings.secrets.json");
        JwtPublicKeyPath = Path.Combine(configBase, "public.pem");
        JwtPrivateKeyPath = Path.Combine(configBase, "private_pkcs8.pem");
        LogFilePath = Path.Combine(configBase, "logs", "log.txt");
    }

    public static string SecertsPath { get; set; }

    public static string JwtPublicKeyPath { get; set; }

    public static string JwtPrivateKeyPath { get; set; }

    public static string LogFilePath { get; set; }

    static ConfigPaths()
    {
        if(Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            string configBase = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Sirloin");
            SecertsPath = Path.Combine(configBase, "appsettings.secrets.json");
            JwtPublicKeyPath = Path.Combine(configBase, "public.pem");
            JwtPrivateKeyPath = Path.Combine(configBase, "private_pkcs8.pem");
            LogFilePath = Path.Combine(configBase, "Logs", "log.txt");
        }
        else
        {
            const string configBase = "/etc/sirloin/";
            SecertsPath = Path.Combine(configBase, "appsettings.secrets.json");
            JwtPublicKeyPath = Path.Combine(configBase, "public.pem");
            JwtPrivateKeyPath = Path.Combine(configBase, "private_pkcs8.pem");
            LogFilePath = "/var/log/sirloin/log.txt";
        }
    }
}
