using System;
using System.Reflection;
using IngameDebugConsole;
using UnityEngine;

public class TrashHeistDebugCommands
{
    [ConsoleMethod("THHello", "Test a Trash Heist Debug Command")]
    public static string THHelloTest()
    {
        return "Trash Heist Hello!";
    }
}
