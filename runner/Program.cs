using Grpc.Net.Client;
using ProtoBuf.Grpc.Client;

using StepWise.Grpc.Services;

// See https://aka.ms/new-console-template for more information
Console.WriteLine("Hello, World!");

using var channel = GrpcChannel.ForAddress("https://localhost:7184");
var client = channel.CreateGrpcService<IWorkflowService>();