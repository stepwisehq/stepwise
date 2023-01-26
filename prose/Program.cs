using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;

using MessagePack;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

var src = System.IO.File.ReadAllText("./bundle.js");

using (var engine = new V8ScriptEngine(V8ScriptEngineFlags.EnableTaskPromiseConversion)) {
    engine.AddHostType("Console", typeof(Console));

    engine.Execute(src);

    ITypedArray<byte> result = (ITypedArray<byte>)(await engine.Evaluate("prose.foo()").ToTask());

    var decoded = MessagePackSerializer.Deserialize<MyClass>(result.ToArray());

    Console.WriteLine(decoded.Foo);
}

[MessagePackObject]
public class MyClass
{
    // Key attributes take a serialization index (or string name)
    // The values must be unique and versioning has to be considered as well.
    // Keys are described in later sections in more detail.
    [Key("foo")]
    public string Foo { get; set; }
}