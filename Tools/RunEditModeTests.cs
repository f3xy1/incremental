using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// The prototype tests live in Assembly-CSharp. Run their NUnit assertions directly,
// including fixture setup/teardown, without changing the project's assembly layout.
public static class VhsEditModeTests
{
    public static object Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Run EditMode checks before Play");
        var checks = new List<string>();
        foreach (var type in typeof(VhsInheritance.VhsGameController).Assembly.GetTypes()
            .Where(type => type.Namespace == "VhsInheritance.Tests" && type.Name.EndsWith("Tests")))
        {
            var methods = type.GetMethods();
            foreach (var test in methods.Where(method => Has(method, "NUnit.Framework.TestAttribute")))
            {
                var fixture = Activator.CreateInstance(type);
                try
                {
                    foreach (var setup in methods.Where(method => Has(method, "NUnit.Framework.SetUpAttribute"))) setup.Invoke(fixture, null);
                    test.Invoke(fixture, null);
                    checks.Add(type.Name + "." + test.Name);
                }
                catch (TargetInvocationException ex) { throw new Exception(type.Name + "." + test.Name, ex.InnerException); }
                finally
                {
                    foreach (var teardown in methods.Where(method => Has(method, "NUnit.Framework.TearDownAttribute"))) teardown.Invoke(fixture, null);
                }
            }
        }
        if (checks.Count == 0) throw new Exception("No NUnit assertions were found");
        Directory.CreateDirectory("Temp/verification");
        var report = new Report { passed = checks.Count, checks = checks.ToArray() };
        File.WriteAllText("Temp/verification/editmode-assertions.json", JsonUtility.ToJson(report, true));
        return report;
    }
    static bool Has(MethodInfo method, string name) => method.GetCustomAttributes(false).Any(attr => attr.GetType().FullName == name);
    [Serializable] public sealed class Report { public int passed; public string[] checks; }
}
