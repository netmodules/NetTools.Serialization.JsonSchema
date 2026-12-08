using NetTools.Serialization.JsonSchemaAttributes;
using NetTools.Serialization.JsonSchemaAttributes.Internal;
using NetTools.Serialization.JsonSchemaEnums;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace NetTools.Serialization.TestApplication
{
    class Program
    {
        private static int _totalTests;
        private static int _passedTests;
        private static int _failedTests;

        static void Main(string[] args)
        {
            /*
             * If you're planning on implementing more JSON Schema specification in this project, here is the documentation:
             * https://json-schema.org/understanding-json-schema/UnderstandingJSONSchema.pdf
             */

            Log("=================================================================");
            Log("NetTools.Serialization.JsonSchema TestApplication");
            Log("=================================================================");

            // 1. Test shallow schema with TypeOverrides and AutoCamelCase
            var shallowJsonSchema = new JsonSchema(new JsonSchemaOptions()
            {
                AutoCamelCase = true,
                //SchemaRefUrl = new Uri("https://NetTools.com/json-schema/"),
                SchemaType = JsonSchemaOptions.JsonSchemaType.Shallow,
                TypeOverrides = new Dictionary<Type, JsonSchemaAttribute>
                {
                    {
                        typeof(TestClass),
                        new JsonSchemaAttributeGroup(
                            new JsonSchemaType(BasicType.String),
                            new JsonSchemaMinMaxLength(0, 20)
                        )
                    },
                    {
                        typeof(TimeSpan),
                        new JsonSchemaAttributeGroup(
                            new JsonSchemaType(BasicType.String),
                            new JsonSchemaFormat(StringFormat.Duration)
                        )
                    }
                }
            });

            RunTest(
                "Generate Shallow Schema for DummyEvent",
                "Generating a shallow JSON Schema for DummyEvent (depth 10) with AutoCamelCase and TypeOverrides for TestClass and TimeSpan.",
                () =>
                {
                    var dummySchema = shallowJsonSchema.FromType<DummyEvent>(10);
                    var dummySchemaString = Json.ToJson(dummySchema).BeautifyJson();
                    var passed = dummySchema != null
                        && dummySchema.Count > 0
                        && dummySchema.ContainsKey("properties")
                        && !string.IsNullOrWhiteSpace(dummySchemaString);

                    return (passed, $"Generated {dummySchema?.Count ?? 0} top-level schema entries ({dummySchemaString?.Length ?? 0} JSON chars).");
                });

            // 2. Configure nested schema generator with SchemaRefUrl and TypeOverrides
            var nestedJsonSchema = new JsonSchema(new JsonSchemaOptions()
            {
                AutoCamelCase = true,
                SchemaRefUrl = new Uri("https://NetTools.com/json-schema/"),
                SchemaType = JsonSchemaOptions.JsonSchemaType.Nested,
                TypeOverrides = new Dictionary<Type, JsonSchemaAttribute>
                {
                    {
                        typeof(TimeSpan),
                        new JsonSchemaAttributeGroup(
                            new JsonSchemaType(BasicType.String),
                            new JsonSchemaFormat(StringFormat.Duration)
                        )
                    },
                    {
                        typeof(DateTime),
                        new JsonSchemaAttributeGroup(
                            new JsonSchemaType(BasicType.String),
                            new JsonSchemaFormat(StringFormat.DateTime)
                        )
                    },
                    {
                        typeof(Uri),
                        new JsonSchemaAttributeGroup(
                            new JsonSchemaType(BasicType.String),
                            new JsonSchemaFormat(StringFormat.Uri)
                        )
                    }
                }
            });

            RunTest(
                "Generate Nested Schema for NetModules.Events.GetSettingEvent",
                "Generating a nested JSON Schema for NetModules.Events.GetSettingEvent (depth 10) with SchemaRefUrl and TypeOverrides.",
                () =>
                {
                    var settingSchema = nestedJsonSchema.FromType<NetModules.Events.GetSettingEvent>(10);
                    var settingSchemaString = Json.ToJson(settingSchema).BeautifyJson();
                    var passed = settingSchema != null
                        && settingSchema.Count > 0
                        && settingSchema.ContainsKey("$id")
                        && !string.IsNullOrWhiteSpace(settingSchemaString);

                    return (passed, $"Generated {settingSchema?.Count ?? 0} top-level schema entries ({settingSchemaString?.Length ?? 0} JSON chars).");
                });

            Dictionary<string, object> dummyNestedSchema = null;

            RunTest(
                "Generate Nested Schema for DummyEvent",
                "Generating a nested JSON Schema for DummyEvent (depth 10) with SchemaRefUrl and TypeOverrides.",
                () =>
                {
                    dummyNestedSchema = nestedJsonSchema.FromType<DummyEvent>(10);
                    var dummySchemaString = Json.ToJson(dummyNestedSchema).BeautifyJson();
                    var passed = dummyNestedSchema != null
                        && dummyNestedSchema.Count > 0
                        && dummyNestedSchema.ContainsKey("$id")
                        && dummyNestedSchema.ContainsKey("properties")
                        && !string.IsNullOrWhiteSpace(dummySchemaString);

                    return (passed, $"Generated {dummyNestedSchema?.Count ?? 0} top-level schema entries ({dummySchemaString?.Length ?? 0} JSON chars).");
                });

            var dummyEvent = new DummyEvent()
            {
                // Required
                Meta = new Dictionary<string, object>(),
            };

            RunValidationTest(
                "Validate DummyEvent Missing Required Field",
                "Validating DummyEvent where required property TestArrayOfStrings is not set (expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyEvent.ToDictionary(), dummyNestedSchema, out var details);
                    return (valid, details);
                });

            // Required minimum of 1 item
            dummyEvent.TestArrayOfStrings = new List<string>()
            {
                "Hello World!"
            };

            RunValidationTest(
                "Validate DummyEvent with TestInt1 Below Minimum",
                "Validating DummyEvent with TestArrayOfStrings populated, but TestInt1 = 0 which is below minimum 1 (expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyEvent.ToDictionary(), dummyNestedSchema, out var details);
                    return (valid, details);
                });

            dummyEvent.TestInt1 = 1;

            RunValidationTest(
                "Validate DummyEvent with TestInt2 Below Minimum",
                "Validating DummyEvent with TestInt1 = 1, but TestInt2 = 0 which is below minimum 1000 (expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyEvent.ToDictionary(), dummyNestedSchema, out var details);
                    return (valid, details);
                });

            dummyEvent.TestInt2 = 1000;

            RunValidationTest(
                "Validate DummyEvent with All Required and Minimum Constraints Met",
                "Validating DummyEvent with Meta, TestArrayOfStrings, TestInt1 = 1, and TestInt2 = 1000 (expecting valid).",
                expectedValid: true,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyEvent.ToDictionary(), dummyNestedSchema, out var details);
                    return (valid, details);
                });

            dummyEvent.TestString = "d";

            RunValidationTest(
                "Validate DummyEvent with TestString Below MinLength",
                "Validating DummyEvent with TestString = \"d\" (length 1, below minLength 2; expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyEvent.ToDictionary(), dummyNestedSchema, out var details);
                    return (valid, details);
                });

            dummyEvent.TestString = "do";
            var dummyDictionary = dummyEvent.ToDictionary();

            RunValidationTest(
                "Validate DummyEvent with TestString Meeting MinMaxLength",
                "Validating DummyEvent dictionary with TestString = \"do\" (length 2, satisfies min/max length 2; expecting valid).",
                expectedValid: true,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyDictionary, dummyNestedSchema, out var details);
                    return (valid, details);
                });

            dummyDictionary["testEnum"] = "blahblah";

            RunValidationTest(
                "Validate DummyEvent with Invalid Enum Value",
                "Validating DummyEvent dictionary with testEnum = \"blahblah\" which is not a valid TestEnum value (expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema(dummyDictionary, dummyNestedSchema, out var details);
                    return (valid, details);
                });

            var testByteArrayValidation = new Dictionary<string, object>()
            {
                {
                    "bytes",
                    new int[]
                    {
                        256,
                        257,
                        258
                    }
                }
            };

            RunValidationTest(
                "Validate TestByteArrayValidation with Out-of-Range Byte Values",
                "Validating byte[] schema against [256, 257, 258] where 256 exceeds byte.MaxValue 255 (expecting invalid).",
                expectedValid: false,
                () =>
                {
                    var valid = nestedJsonSchema.ValidateSchema<TestByteArrayValidation>(testByteArrayValidation, out var details);
                    return (valid, details);
                });

            var testByteArrayValidation2 = new Dictionary<string, object>()
            {
                {
                    "bytes",
                    new int[]
                    {
                        0,
                        1,
                        255
                    }
                }
            };

            RunValidationTest(
                "Validate TestByteArrayValidation with Valid Byte Values",
                "Validating byte[] schema against [0, 1, 255] using JsonSchema.Default (expecting valid).",
                expectedValid: true,
                () =>
                {
                    var valid = JsonSchema.Default.ValidateSchema<TestByteArrayValidation>(testByteArrayValidation2, out var details);
                    return (valid, details);
                });

            Log("=================================================================");
            Log($"Test Summary: {_passedTests}/{_totalTests} passed, {_failedTests} failed.");
            Log("=================================================================");

            Environment.ExitCode = _failedTests > 0 ? 1 : 0;

            if (Debugger.IsAttached)
            {
                Debugger.Break();
            }
        }

        private static void RunTest(string name, string description, Func<(bool Passed, string Details)> test)
        {
            _totalTests++;
            Log(string.Empty);
            Log($"[Test {_totalTests}] {name}");
            Log($"  Doing: {description}");

            try
            {
                var (passed, details) = test();
                if (passed)
                {
                    _passedTests++;
                    Log($"  Result: SUCCESS - {details}");
                }
                else
                {
                    _failedTests++;
                    Log($"  Result: FAILURE - {details}");
                }
            }
            catch (Exception ex)
            {
                _failedTests++;
                Log($"  Result: FAILURE (Exception) - {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static void RunValidationTest(string name, string description, bool expectedValid, Func<(bool ActualValid, List<string> ValidationDetails)> test)
        {
            RunTest(name, description, () =>
            {
                var (actualValid, validationDetails) = test();
                var passed = actualValid == expectedValid;
                var detailText = validationDetails != null && validationDetails.Count > 0
                    ? $" Validation messages: {string.Join(" | ", validationDetails)}"
                    : string.Empty;

                return (passed, $"Expected valid={expectedValid}, Actual valid={actualValid}.{detailText}");
            });
        }

        private static void Log(string message)
        {
            Console.WriteLine(message);

//#if DEBUG
//            Debug.WriteLine(message);
//#else
            if (Debugger.IsAttached)
            {
                Debugger.Log(0, "TestApplication", message + Environment.NewLine);
            }
//#endif
        }
    }

    public class TestByteArrayValidation
    {
        public byte[] Bytes { get; set; }
    }
}
