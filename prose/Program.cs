using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;

using MessagePack;
using System.Reflection;



// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

var src = System.IO.File.ReadAllText("./bundle.js");

var embeddedProvider = new EmbeddedFileProvider(Assembly.GetExecutingAssembly());
using (var reader = embeddedProvider.GetFileInfo("dist/bundle.js").CreateReadStream())
{
    // Dumps the bundled JS code
    // Console.WriteLine(new StreamReader(reader).ReadToEnd());
}

using (var engine = new V8ScriptEngine(V8ScriptEngineFlags.EnableTaskPromiseConversion)) {

    engine.Script.window = engine.Script;
    engine.Script.crypto = new Crypto();
    engine.AddHostType("Console", typeof(Console));

    engine.Execute(src);

    dynamic foo = engine.Evaluate("prose.foo");

    // var result = (ITypedArray<byte>)(await foo("Hello!!"));
    

    var watch = new System.Diagnostics.Stopwatch();
    Console.WriteLine($"HighRes: {System.Diagnostics.Stopwatch.IsHighResolution}");

    // var result = foo("Hello!!");

    watch.Start();

    var result = (ITypedArray<byte>)(await foo("Hello World!!"));

    Console.WriteLine($"Execution Time: {watch.Elapsed} ms");

    watch.Restart();

    var result1 = (ITypedArray<byte>)(await foo("Hello!!"));

    // result = (ITypedArray<byte>)(await foo("Hello!!"));

    watch.Stop();

    Console.WriteLine($"Execution Time: {watch.Elapsed} ms");

    var decoded = MessagePackSerializer.Deserialize<dynamic>(result.ToArray());
    var decoded1 = MessagePackSerializer.Deserialize<dynamic>(result1.ToArray());

    Console.WriteLine(ObjectDumper.Dump(decoded));
    Console.WriteLine(ObjectDumper.Dump(decoded1));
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
    public required string Foo { get; init; }
}