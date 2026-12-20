if (args.Length == 0 || args[0] is "-h" or "--help")
{
    Console.WriteLine("Usage: autotranslator --to <language> [--from <language>] <text...>");
    return args.Length == 0 ? 1 : 0;
}

Console.Error.WriteLine("Translation is not available yet: no providers are registered.");
return 1;
