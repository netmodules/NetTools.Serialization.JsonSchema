![NetTools.Serialization.JsonSchema](https://raw.githubusercontent.com/netmodules/NetTools.Serialization.JsonSchema/master/assets/banner.png)
[![NuGet](https://img.shields.io/nuget/v/NetTools.Serialization.JsonSchema.svg?style=flat-square&logo=nuget&color=004880)](https://www.nuget.org/packages/NetTools.Serialization.JsonSchema/)
[![Downloads](https://img.shields.io/nuget/dt/NetTools.Serialization.JsonSchema.svg?style=flat-square&logo=nuget&color=0078D4)](https://www.nuget.org/packages/NetTools.Serialization.JsonSchema)
[![Stars](https://img.shields.io/github/stars/netmodules/NetTools.Serialization.JsonSchema?style=flat-square&logo=github)](https://github.com/netmodules/NetTools.Serialization.JsonSchema)
[![License](https://img.shields.io/badge/License-MIT-green?style=flat-square)](https://tldrlegal.com/license/mit-license)
[![Frameworks](https://img.shields.io/badge/.NET%20Standard-2.1-512BD4.svg?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![NetModules](https://img.shields.io/badge/Organization-NetModules%20Ltd-0EA5E9.svg)](https://github.com/netmodules)

# NetTools.Serialization.JsonSchema

**NetTools.Serialization.JsonSchema** is a lightweight, zero-dependency `.NET Standard 2.1` class library by [NetModules Ltd](https://netmodules.net/) for automatic JSON Schema generation from .NET objects and types, along with built-in schema validation.

- **Full Documentation:** Read the complete API, attribute, format, and validation guide in [DOCUMENTATION.md](DOCUMENTATION.md).
- **JSON Serialization:** Pair with [NetTools.Serialization.Json](https://github.com/netmodules/NetTools.Serialization.Json) or any .NET JSON serializer (`System.Text.Json`, `Newtonsoft.Json`).
- **More from NetModules Ltd:** Explore our open-source ecosystem at [github.com/netmodules](https://github.com/netmodules).
- **Specification:** Learn more about JSON Schema at [json-schema.org](https://json-schema.org/).

## Features

- **Zero Dependencies:** Targets `.NET Standard 2.1` with no third-party package requirements.
- **Zero-Configuration Generation:** Automatically generate JSON Schema (Draft 2020-12) from any .NET class, struct, enum, collection, or dictionary.
- **Attribute-Driven Customization:** Decorate classes, properties, and fields with rich attributes (`[JsonSchemaRequired]`, `[JsonSchemaTitle]`, `[JsonSchemaFormat]`, `[JsonSchemaMinMaxValue]`, `[JsonSchemaPattern]`, `[JsonSchemaCustom]`, and more).
- **Built-In Validation:** Validate objects, dictionaries, arrays, and primitive values against generated or custom schemas, with configurable options (`JsonSchemaValidationOptions`) and 25+ default string format validators.
- **UI & Form Rendering Hints:** Includes custom string formats (`Multiline`, `Password`, `RichText`, `Color`, `FileBase64`, `NoAutoComplete`) and custom metadata attributes designed to work smoothly with web UI generators such as [JSON Form](https://github.com/jsonform/jsonform).
- **Fully Extensible:** Plug in custom `IJsonSchemaStringValidators`, custom `IJsonSchemaObjectParser` implementations, and global `TypeOverrides` for framework or third-party types.
- **Serializer-Agnostic Output:** Returns a standard .NET `Dictionary<string, object>` ready to serialize with your preferred JSON library.

## Getting Started

### Installation

Install **NetTools.Serialization.JsonSchema** from NuGet:

```bash
dotnet add package NetTools.Serialization.JsonSchema
```

Or via the Visual Studio Package Manager Console:

```powershell
Install-Package NetTools.Serialization.JsonSchema
```

### Quick Examples

#### 1. Generate a JSON Schema

Generate a JSON Schema dictionary directly from any .NET type:

```csharp
using System;
using NetTools.Serialization;

public class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
    public bool IsEmployed { get; set; }
}

// Generate JSON Schema dictionary
var schema = JsonSchema.Default.FromType<Person>();

// Serialize the schema dictionary to JSON using your preferred serializer
string jsonSchema = NetTools.Serialization.Json.ToJson(schema);
Console.WriteLine(jsonSchema);
```

#### 2. Attribute-Driven Schema Customization

Decorate your classes and properties to emit titles, descriptions, constraints, and UI format hints:

```csharp
using System;
using NetTools.Serialization;
using NetTools.Serialization.JsonSchemaAttributes;
using NetTools.Serialization.JsonSchemaEnums;

[JsonSchemaTitle("Product")]
[JsonSchemaDescription("Represents a catalog product.")]
public class Product
{
    [JsonSchemaRequired]
    [JsonSchemaTitle("ID")]
    [JsonSchemaDescription("The unique identifier for a product.")]
    public int Id { get; set; }

    [JsonSchemaRequired]
    [JsonSchemaTitle("Name")]
    [JsonSchemaMinLength(5)]
    [JsonSchemaDescription("The name of the product.")]
    public string Name { get; set; }

    [JsonSchemaRequired]
    [JsonSchemaMinValue(0)]
    [JsonSchemaTitle("Price")]
    [JsonSchemaDescription("The price of the product.")]
    public double Price { get; set; }

    [JsonSchemaTitle("Description")]
    [JsonSchemaMinMaxLength(0, 1000)]
    [JsonSchemaFormat(StringFormat.Multiline)]
    [JsonSchemaDescription("The description of the product.")]
    public string Description { get; set; }
}

// Generate JSON Schema with attributes applied
var schema = JsonSchema.Default.FromType<Product>();

string jsonSchema = NetTools.Serialization.Json.ToJson(schema);
Console.WriteLine(jsonSchema);
```

#### 3. Validate Data Against a Schema

Validate dictionaries, objects, collections, or primitive values against a generated or custom schema:

```csharp
using System;
using System.Collections.Generic;
using NetTools.Serialization;

var schema = JsonSchema.Default.FromType<Product>();

var product = new Dictionary<string, object>
{
    { "Id", 1 },
    { "Name", "Example Product" },
    { "Price", 19.99 }
};

var valid = JsonSchema.Default.ValidateSchema(product, schema, out var validationDetails);

Console.WriteLine(valid ? "Valid Product JSON!" : "Invalid Product JSON!");

if (!valid)
{
    Console.WriteLine($"Validation Errors: {string.Join('\n', validationDetails)}");
}
```

`[JsonSchemaFormat]` and `[JsonSchemaAdditionalFormat]` validation are supported out of the box for `StringFormat` values, and can be customized by passing your own `IJsonSchemaStringValidators` implementation to the `JsonSchema` constructor.

## Documentation

See **[DOCUMENTATION.md](DOCUMENTATION.md)** for full documentation covering:

- `JsonSchema` generation methods, `propertyDepth`, and automatic .NET type mappings
- `JsonSchemaOptions` (`AutoCamelCase`, `Shallow` vs `Nested`, `$ref`/`$id` URLs, `TypeOverrides`, `ExcludeSchemaDraft`, `UseAnyTypeArray`)
- Complete reference for every attribute in `NetTools.Serialization.JsonSchemaAttributes`
- All `StringFormat` values and default validation rules
- Validation overloads and `JsonSchemaValidationOptions`
- Writing custom `IJsonSchemaStringValidators` and `IJsonSchemaObjectParser` implementations

## Contributing

We welcome contributions! To get involved:

1. Fork [NetTools.Serialization.JsonSchema](https://github.com/netmodules/NetTools.Serialization.JsonSchema), make your improvements, and submit a pull request.
2. Code will be reviewed upon submission.
3. Join discussions or report bugs via the [issues board](https://github.com/netmodules/NetTools.Serialization.JsonSchema/issues).

## License

**NetTools.Serialization.JsonSchema** is licensed under the [MIT License](https://tldrlegal.com/license/mit-license), allowing unrestricted use, modification, and distribution. If you use NetTools.Serialization.JsonSchema in your own project, we would love to hear about your experience and possibly feature you on our website!

[NetModules Ltd](https://netmodules.net/) | [GitHub (@netmodules)](https://github.com/netmodules)
