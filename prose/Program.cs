using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;

using System.Security.Cryptography;

using MessagePack;


// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

var src = System.IO.File.ReadAllText("./bundle.js");

using (var engine = new V8ScriptEngine(V8ScriptEngineFlags.EnableTaskPromiseConversion)) {

    engine.Script.window = engine.Script;
    engine.Script.crypto = new Crypto();
    engine.AddHostType("Console", typeof(Console));

    engine.Execute(src);

    dynamic foo = engine.Evaluate("prose.main");

    var result = (ITypedArray<byte>)(await foo("Hello!!"));

    var decoded = MessagePackSerializer.Deserialize<dynamic>(result.ToArray());

    Console.WriteLine(ObjectDumper.Dump(decoded));
}

// https://github.com/microsoft/ClearScript/issues/464#issuecomment-1353227333
public sealed class Crypto {
    private readonly Random _random = new Random();
    public unsafe ITypedArray getRandomValues(ITypedArray array) {
        var size = Convert.ToInt32(array.Size);
        array.InvokeWithDirectAccess(pBytes => {
            RandomNumberGenerator.Fill(new Span<byte>(pBytes.ToPointer(), size));
        });
        return array;
    }
}

[MessagePackObject]
public class MyClass
{
    [Key("foo")]
    public string Foo { get; set; }
}