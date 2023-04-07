using System.Text.Json;
using System.Text.Json.Serialization;
using Xunit.Abstractions;

using StepWise.Orchestration;

namespace test;

public class UnitTest1
{
    ITestOutputHelper Output;

    public UnitTest1(ITestOutputHelper output)
    {
        Output = output;
    }

    [Fact]
    public void Test1()
    {

        JsonSerializerOptions options = new JsonSerializerOptions{
            Converters ={
                new JsonStringEnumConverter()
            },

        };

        var workflow = JsonSerializer.Deserialize<Workflow>("""
        {
            "StartAt": "Foo1",
            "States": {
                "Foo1": {
                    "Type": "Task",
                    "Next": "Foo9",
                    "Prompts": {
                      "SomeBool" : {
                        "Type" : "Boolean",
                        "Default" : true
                      },
                      "SomeText" : {
                        "Type" : "Text",
                        "Label": "Enter some text pls!",
                        "Default" : "Hello World!!"
                      }
                    }
                }
            }
        }
        """, options);

        Output.WriteLine(workflow.Dump());
    }

    // [Fact]
    // public void Test2() {
    //
    //     JsonSerializerOptions options = new JsonSerializerOptions{
    //         Converters ={
    //             new JsonStringEnumConverter()
    //         },
    //
    //     };
    //
    //     var workflow = new Workflow() {
    //         StartAt = "Foo1",
    //         States = new() {
    //             ["Foo1"] = new TaskState() {
    //                 Next = "Foo21"
    //             }
    //         }
    //     };
    //
    //
    //     Output.WriteLine(workflow.Dump());
    // }
}