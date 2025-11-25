using System.Runtime.CompilerServices;

namespace Quantum.Devhouse
{
    /// <summary>
    /// Lightweight version of our Unity ConsoleLog, for quantum
    /// </summary>
    public static class BetterLog
    {
        public static void Debug(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Quantum.Log.Debug(GenerateDebugMsg(f, msg, fp, l, m));

        public static void Log(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Debug(f, msg, fp, l, m);
        
        public static void Info(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Quantum.Log.Info(GenerateDebugMsg(f, msg, fp, l, m));
        
        public static void Warn(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Quantum.Log.Warn(GenerateDebugMsg(f, msg, fp, l, m));

        public static void LogWarning(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Warn(f, msg, fp, l, m);

        public static void Error(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Quantum.Log.Error(GenerateDebugMsg(f, msg, fp, l, m));

        public static void LogError(Frame f, string msg, [CallerFilePath] string fp = "",
            [CallerLineNumber] int l = 0, [CallerMemberName] string m = "") => Error(f, msg, fp, l, m);

        private static string GenerateDebugMsg(Frame f, string output, string filePath, int lineNum, string methodName)
        {
            string verifString = f != null ? f.IsVerified.ToString() : "????";
            string frameNumString = f != null ? f.Number.ToString() : "????";

            return $"[{GetFileNameFromPath(filePath)}:{lineNum} | Method: {methodName}][V:{verifString}|F#:{frameNumString}]" +
                $"\n{output}";
        }

        private static string GetFileNameFromPath(string path) => path.Substring(path.LastIndexOf('\\') + 1);
    }
}
