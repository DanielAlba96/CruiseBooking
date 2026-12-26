using System.Reflection;
using Microsoft.Agents.AI;
foreach (var m in typeof(AIAgent).GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
    Console.WriteLine(m);
Console.WriteLine("--- CreateSession ---");
foreach (var m in typeof(AIAgent).GetMethods().Where(m=>m.Name.Contains("CreateSession")))
    Console.WriteLine(m);
