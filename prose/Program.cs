using Microsoft.ClearScript;
using Microsoft.ClearScript.JavaScript;
using Microsoft.ClearScript.V8;
using Microsoft.Extensions.FileProviders;
using System.Security.Cryptography;

using BenchmarkDotNet.Running;

using MessagePack;
using System.Reflection;

BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
