using System.Text.RegularExpressions;

namespace Sirloin.Users;

public static partial class SirloinUserConst
{
    public const int MaxNameLength = 10;

    public const int StaffAccountLength = 9;
    
    public const string StaffAccountRegexPattern = @"^[A-Z0-9]{9}$";

    [GeneratedRegex(StaffAccountRegexPattern)]
    public static partial Regex StaffAccountRegex();
}