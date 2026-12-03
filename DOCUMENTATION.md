# NetTools.Serialization.JsonSchema Documentation

**NetTools.Serialization.JsonSchema** is a zero-dependency `.NET Standard 2.1` library by [NetModules Ltd](https://netmodules.net/) for generating JSON Schema dictionaries from .NET types and validating objects, dictionaries, collections, and primitive values against generated or custom JSON Schemas.

- **Repository:** [https://github.com/netmodules/NetTools.Serialization.JsonSchema](https://github.com/netmodules/NetTools.Serialization.JsonSchema)
- **Organization:** [https://github.com/netmodules](https://github.com/netmodules)
- **Companion Serializer:** [NetTools.Serialization.Json](https://github.com/netmodules/NetTools.Serialization.Json)
- **JSON Schema Specification:** [https://json-schema.org/](https://json-schema.org/)

---

## Table of Contents

1. [Installation and Requirements](#installation-and-requirements)
2. [Namespaces Overview](#namespaces-overview)
3. [Quick Start](#quick-start)
4. [Generating JSON Schemas](#generating-json-schemas)
   - [Using JsonSchema.Default vs Custom Instances](#using-jsonschemadefault-vs-custom-instances)
   - [Property Depth and Nested Types](#property-depth-and-nested-types)
   - [Automatic .NET Type Mapping](#automatic-net-type-mapping)
   - [Enums and Nullable Types](#enums-and-nullable-types)
5. [Configuration with JsonSchemaOptions](#configuration-with-jsonschemaoptions)
   - [Shallow vs Nested Schemas and $ref URLs](#shallow-vs-nested-schemas-and-ref-urls)
   - [Global Type Overrides with JsonSchemaAttributeGroup](#global-type-overrides-with-jsonschemaattributegroup)
6. [Attribute Reference](#attribute-reference)
   - [Metadata and Visibility Attributes](#metadata-and-visibility-attributes)
   - [Type and Naming Attributes](#type-and-naming-attributes)
   - [Object and Required Property Attributes](#object-and-required-property-attributes)
   - [String Constraint Attributes](#string-constraint-attributes)
   - [Numeric Constraint Attributes](#numeric-constraint-attributes)
   - [Array Constraint Attributes](#array-constraint-attributes)
   - [Attribute Merging and Array Item Inheritance](#attribute-merging-and-array-item-inheritance)
   - [Reserved (Not Yet Implemented) Attributes](#reserved-not-yet-implemented-attributes)
7. [String Formats Reference](#string-formats-reference)
8. [Schema Validation](#schema-validation)
   - [Validation Overloads](#validation-overloads)
   - [JsonSchemaValidationOptions](#jsonschemavalidationoptions)
   - [Validation Behavior and Notes](#validation-behavior-and-notes)
9. [Extensibility](#extensibility)
   - [Custom String Format Validators (IJsonSchemaStringValidators)](#custom-string-format-validators-ijsonschemastringvalidators)
   - [Custom Schema Object Parsers (IJsonSchemaObjectParser)](#custom-schema-object-parsers-ijsonschemaobjectparser)
10. [Enumerations Reference](#enumerations-reference)
11. [License](#license)

---

## Installation and Requirements

**NetTools.Serialization.JsonSchema** targets **.NET Standard 2.1** and has **zero external dependencies**. It works across .NET Core 3.0+, .NET 5/6/7/8/9/10, and any runtime compatible with .NET Standard 2.1.

### .NET CLI

```bash
dotnet add package NetTools.Serialization.JsonSchema
```

### Package Manager Console

```powershell
Install-Package NetTools.Serialization.JsonSchema
```

### PackageReference

```xml
<PackageReference Include="NetTools.Serialization.JsonSchema" Version="1.1.30" />
```

Because `NetTools.Serialization.JsonSchema` returns standard `Dictionary<string, object>` instances, you can serialize generated schemas to JSON text with any serializer you prefer, such as [NetTools.Serialization.Json](https://github.com/netmodules/NetTools.Serialization.Json), `System.Text.Json`, or `Newtonsoft.Json`.

---

## Namespaces Overview

| Namespace | Contents |
| :--- | :--- |
| `NetTools.Serialization` | `JsonSchema`, `JsonSchemaOptions`, `JsonSchemaValidationOptions`, `JsonSchemaAttributeGroup` |
| `NetTools.Serialization.JsonSchemaAttributes` | All declarative schema attributes (such as `JsonSchemaRequired`, `JsonSchemaTitle`, `JsonSchemaFormat`, `JsonSchemaMinMaxValue`, etc.) |
| `NetTools.Serialization.JsonSchemaAttributes.Internal` | Base `JsonSchemaAttribute` class (referenced when defining `JsonSchemaOptions.TypeOverrides` or custom parsers) |
| `NetTools.Serialization.JsonSchemaClasses` | Intermediate schema model types: `JsonSchemaObject` and `PrimitiveType` |
| `NetTools.Serialization.JsonSchemaEnums` | `BasicType`, `NamingConvention`, and `StringFormat` |
| `NetTools.Serialization.JsonSchemaInterfaces` | Extension points: `IJsonSchemaObjectParser` and `IJsonSchemaStringValidators` |

---

## Quick Start

```csharp
using System;
using System.Collections.Generic;
using System.Text.Json;
using NetTools.Serialization;
using NetTools.Serialization.JsonSchemaAttributes;
using NetTools.Serialization.JsonSchemaEnums;

[JsonSchemaTitle("Customer")]
[JsonSchemaDescription("Represents a registered customer profile.")]
public class Customer
{
    [JsonSchemaRequired]
    [JsonSchemaTitle("Customer ID")]
    [JsonSchemaMinValue(1)]
    public int Id { get; set; }

    [JsonSchemaRequired]
    [JsonSchemaTitle("Full Name")]
    [JsonSchemaMinMaxLength(2, 100)]
    public string FullName { get; set; }

    [JsonSchemaRequired]
    [JsonSchemaFormat(StringFormat.Email)]
    public string Email { get; set; }

    [JsonSchemaMinItems(1)]
    public List<string> Roles { get; set; }
}

// 1. Configure a JsonSchema generator
var generator = new JsonSchema(new JsonSchemaOptions
{
    AutoCamelCase = true,
    SchemaType = JsonSchemaOptions.JsonSchemaType.Nested
});

// 2. Generate a JSON Schema dictionary
Dictionary<string, object> schema = generator.FromType<Customer>(propertyDepth: 3);

// 3. Serialize to JSON using your preferred serializer
string json = JsonSerializer.Serialize(schema, new JsonSerializerOptions { WriteIndented = true });
Console.WriteLine(json);

// 4. Validate a payload against the generated schema
var payload = new Dictionary<string, object>
{
    { "id", 42 },
    { "fullName", "Jane Doe" },
    { "email", "jane.doe@example.com" },
    { "roles", new List<string> { "admin" } }
};

bool isValid = generator.ValidateSchema(payload, schema, out List<string> errors);
Console.WriteLine(isValid ? "Valid!" : $"Invalid: {string.Join("; ", errors)}");
```

---

## Generating JSON Schemas

### Using JsonSchema.Default vs Custom Instances

`JsonSchema` provides a ready-to-use singleton via `JsonSchema.Default` as well as three constructors for custom configuration:

| Entry Point | Description |
| :--- | :--- |
| `JsonSchema.Default` | Static lazily initialized instance created with `new JsonSchema(new JsonSchemaOptions())`. |
| `new JsonSchema(JsonSchemaOptions options)` | Uses the default `DefaultJsonSchemaObjectParser` with your `options` and the default `DefaultJsonSchemaStringValidators`. |
| `new JsonSchema(JsonSchemaOptions options, IJsonSchemaStringValidators stringValidators)` | Uses the default parser with your `options` and custom string format validators. |
| `new JsonSchema(IJsonSchemaObjectParser parser, IJsonSchemaStringValidators stringValidators = null)` | Uses a custom parser (or the default parser if `parser` is `null`) and optional custom string validators. |

> **Note on `AutoCamelCase` default:** Creating `new JsonSchemaOptions()` leaves `AutoCamelCase` at its C# default (`false`). If you pass `null` for `parser` in `new JsonSchema((IJsonSchemaObjectParser)null)`, the internal parser initializes a fallback options instance with `AutoCamelCase = true`. Explicitly set `AutoCamelCase` on `JsonSchemaOptions` whenever you want predictable casing.

### Schema Generation Methods

| Method | Return Type | Description |
| :--- | :--- | :--- |
| `FromType<T>(byte propertyDepth = 1)` | `Dictionary<string, object>` | Generates a JSON Schema dictionary for generic type `T`. |
| `FromType(Type t, byte propertyDepth = 1)` | `Dictionary<string, object>` | Generates a JSON Schema dictionary for runtime `Type t`. |
| `GetJsonSchemaObject(Type t, byte propertyDepth)` | `JsonSchemaObject` | Reflects type `t` into an intermediate `JsonSchemaObject` tree. Useful when authoring a custom `IJsonSchemaObjectParser`. |
| `FromJsonSchemaObject(JsonSchemaObject schemaObject)` | `Dictionary<string, object>` | Converts an existing `JsonSchemaObject` into a JSON Schema dictionary using the configured parser. |

### Property Depth and Nested Types

The `propertyDepth` parameter (default `1`) controls how many levels of child properties and fields are reflected when building the `JsonSchemaObject` tree:

- `propertyDepth = 1`: Includes the root type and its immediate properties/fields.
- `propertyDepth = 2` or higher: Recursively reflects nested complex types up to the specified depth (for example, `generator.FromType<Order>(propertyDepth: 5)`).
- Direct self-references (where a field or property has the exact same type as its declaring class) are automatically skipped to prevent infinite recursion.

By default, top-level schemas include:

```json
"$schema": "https://json-schema.org/draft/2020-12/schema"
```

Set `JsonSchemaOptions.ExcludeSchemaDraft = true` to omit `$schema`.

### Automatic .NET Type Mapping

Public properties and public fields are inspected automatically. Built-in .NET types are mapped to JSON Schema types and constraints out of the box:

| .NET Type | JSON Schema `type` | Automatic Constraints / Output |
| :--- | :--- | :--- |
| `string` | `"string"` | None |
| `char` | `"string"` | `minLength: 1`, `maxLength: 1` |
| `bool` | `"boolean"` | None |
| `byte` | `"integer"` | `minimum: 0`, `maximum: 255` |
| `sbyte` | `"integer"` | `minimum: -128`, `maximum: 127` |
| `short` | `"integer"` | `minimum: -32768`, `maximum: 32767` |
| `ushort` | `"integer"` | `minimum: 0`, `maximum: 65535` |
| `int`, `IntPtr` | `"integer"` | `minimum: int.MinValue`, `maximum: int.MaxValue` |
| `uint`, `UIntPtr` | `"integer"` | `minimum: uint.MinValue`, `maximum: uint.MaxValue` |
| `long` | `"integer"` | `minimum: long.MinValue`, `maximum: long.MaxValue` |
| `ulong` | `"integer"` | `minimum: ulong.MinValue`, `maximum: ulong.MaxValue` |
| `nint`, `nuint` | `"integer"` | Platform-dependent min/max (`IntPtr.Size == 8` uses 64-bit bounds, otherwise 32-bit bounds) |
| `float` | `"number"` | `minimum: float.MinValue`, `maximum: float.MaxValue` |
| `double` | `"number"` | `minimum: double.MinValue`, `maximum: double.MaxValue` |
| `decimal` | `"number"` | `minimum: decimal.MinValue`, `maximum: decimal.MaxValue` |
| `ICollection`, `T[]`, `List<T>` | `"array"` | Emits `items` schema for `T`, or `"any"` when untyped or `object` |
| `IDictionary`, `Dictionary<TKey, TValue>` | `"object"` | Emits `additionalProperties` schema when `TValue` is not `object` |
| `object` | `"any"` | Untyped value |
| Custom classes and structs | `"object"` | Emits `properties` dictionary (and `required` list when marked) |

### Enums and Nullable Types

- **Enums:** Automatically emit an `"enum"` array containing the enum member names. Naming respects `[JsonSchemaValueNamingConvention]` first, and falls back to `JsonSchemaOptions.AutoCamelCase` when set to `NamingConvention.Automatic`.
- **Nullable Value Types (`Nullable<T>`):** Automatically unwrap the underlying type `T`. For nullable enums (`MyEnum?`), `null` is inserted as the first element in the `"enum"` list.

---

## Configuration with JsonSchemaOptions

`JsonSchemaOptions` configures the built-in `DefaultJsonSchemaObjectParser`:

| Field | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `AutoCamelCase` | `bool` | `false` | Converts property names, class-level `required` property names, and automatic enum value names to `camelCase`. |
| `SchemaType` | `JsonSchemaOptions.JsonSchemaType` | `Shallow` | Controls whether nested sub-schemas are expanded inline (`Nested`) or referenced via `$ref` when `SchemaRefUrl` is set (`Shallow`). |
| `SchemaRefUrl` | `Uri` | `null` | Base URI used to emit `$id` on the root schema and `$ref` on child schemas. When `null`, `$id` and `$ref` are omitted. |
| `UseAnyTypeArray` | `bool` | `false` | When `true`, untyped `"any"` array items emit `"type": ["number", "string", "boolean", "object", "array", "null"]` instead of legacy `"type": "any"`. |
| `TypeOverrides` | `Dictionary<Type, JsonSchemaAttribute>` | `null` | Maps any .NET `Type` (including third-party or framework types you cannot annotate directly) to a `JsonSchemaAttribute` or `JsonSchemaAttributeGroup`. |
| `ExcludeSchemaDraft` | `bool` | `false` | When `true`, omits the `"$schema"` keyword from the top-level schema. |

### Shallow vs Nested Schemas and $ref URLs

When `SchemaRefUrl` is configured (for example, `new Uri("https://example.com/schemas/")`):

- The root schema receives an `"$id"` field formatted as `<SchemaRefUrl><FullTypeName>.json` (with any leading `System.` prefix stripped and generic type arguments joined with `+`).
- With `SchemaType = JsonSchemaType.Shallow`, each property emits only `{ "$ref": "<SchemaRefUrl><PropertyTypeName>.json" }`.
- With `SchemaType = JsonSchemaType.Nested`, each property includes its full sub-schema up to `propertyDepth` along with its `"$ref"` URI.
- Your application is responsible for hosting or resolving any `$id` / `$ref` endpoints you advertise.

### Global Type Overrides with JsonSchemaAttributeGroup

Framework types such as `DateTime`, `TimeSpan`, and `Uri` cannot be decorated with attributes directly. Use `JsonSchemaOptions.TypeOverrides` together with `JsonSchemaAttributeGroup` to define how they should appear in generated schemas:

```csharp
using System;
using System.Collections.Generic;
using NetTools.Serialization;
using NetTools.Serialization.JsonSchemaAttributes;
using NetTools.Serialization.JsonSchemaAttributes.Internal;
using NetTools.Serialization.JsonSchemaEnums;

var generator = new JsonSchema(new JsonSchemaOptions
{
    AutoCamelCase = true,
    SchemaType = JsonSchemaOptions.JsonSchemaType.Nested,
    TypeOverrides = new Dictionary<Type, JsonSchemaAttribute>
    {
        {
            typeof(DateTime),
            new JsonSchemaAttributeGroup(
                new JsonSchemaType(BasicType.String),
                new JsonSchemaFormat(StringFormat.DateTime)
            )
        },
        {
            typeof(TimeSpan),
            new JsonSchemaAttributeGroup(
                new JsonSchemaType(BasicType.String),
                new JsonSchemaFormat(StringFormat.Duration)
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
```

---

## Attribute Reference

All attributes live in the `NetTools.Serialization.JsonSchemaAttributes` namespace (except `JsonSchemaAttributeGroup`, which is in `NetTools.Serialization`).

### Metadata and Visibility Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaTitle` | `(string title)` | All | Emits `"title"`. |
| `JsonSchemaDescription` | `(string description)` | All | Emits `"description"`. |
| `JsonSchemaDefault` | `(object @default)` | All | Emits `"default"` (converted via `ToString()`). |
| `JsonSchemaName` | `(string name)` | Field, Property | Overrides the reflected property or field name in the generated schema (does not inherit from `JsonSchemaAttribute`). |
| `JsonSchemaReadOnly` | `(bool readOnly = true)` | All | Emits `"readOnly": true` when enabled. |
| `JsonSchemaHidden` | `(bool ignore = true)` | Field, Property | Excludes the field or property from the generated schema when `true`. |
| `JsonSchemaIgnore` | `(bool ignore = true)` | Field, Property | Alias for `JsonSchemaHidden`; excludes the field or property when `true`. |
| `JsonSchemaCustom` | `(string name, object value)` | All (`AllowMultiple = true`) | Adds an arbitrary key/value pair directly to the generated schema dictionary. Useful for UI form hints (such as JSON Form). Boolean values are stored as lowercase `"true"` / `"false"`. |

### Type and Naming Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaType` | `(BasicType type)` | All | Explicitly sets `"type"` to the lowercase `BasicType` value. |
| `JsonSchemaTypeOverride` | `(Type type)` | All | Replaces the reflected .NET type with `type` when generating the schema (and its `$ref` URI). |
| `JsonSchemaValueNamingConvention` | `(NamingConvention naming)` | Field, Property | Controls enum value casing (`Automatic`, `None`, `Lowercase`, `Uppercase`). |

### Object and Required Property Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaRequired` | `()`<br>`(string attribute)`<br>`(params string[] attributes)`<br>`(List<string> attributes)` | All | On a property/field, use `[JsonSchemaRequired]` (empty constructor) to add that member to the parent object's `"required"` array. On a class, pass property names (`[JsonSchemaRequired("Id", "Name")]`). |
| `JsonSchemaAdditionalProperties` | `(bool allowed)`<br>`(Type type)` | All | When `false`, emits `"additionalProperties": false`. When a `Type` is supplied, generates a sub-schema for `"additionalProperties"`. |

### String Constraint Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaMinLength` | `(uint min)`, `(ulong min)`, `(ushort min)`, `(byte min)` | All | Emits `"minLength"`. |
| `JsonSchemaMaxLength` | `(uint max)`, `(ulong max)`, `(ushort max)`, `(byte max)` | All | Emits `"maxLength"`. |
| `JsonSchemaMinMaxLength` | `(uint min, uint max)`, `(ulong, ulong)`, `(ushort, ushort)`, `(byte, byte)` | All | Emits both `"minLength"` and `"maxLength"`. |
| `JsonSchemaPattern` | `(string pattern)` | All | Emits `"pattern"` (regular expression). |
| `JsonSchemaFormat` | `(StringFormat format)` | All | Emits `"format"` (for example `"email"`, `"uri"`, `"date-time"`, `"multiline"`). |
| `JsonSchemaAdditionalFormat` | `(StringFormat format)`<br>`(params StringFormat[] formats)` | All (`AllowMultiple = true`) | Emits custom `"additionalFormats"` array of format strings (validated alongside `"format"`). Useful for combining hints such as `StringFormat.NoAutoComplete`. |

### Numeric Constraint Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaMinValue` | `(int)`, `(uint)`, `(long)`, `(ulong)`, `(float)`, `(double)`, `(decimal)` | All | Emits `"minimum"`. |
| `JsonSchemaMaxValue` | `(int)`, `(uint)`, `(long)`, `(ulong)`, `(float)`, `(double)`, `(decimal)` | All | Emits `"maximum"`. |
| `JsonSchemaMinMaxValue` | `(min, max)` for `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal` | All | Emits both `"minimum"` and `"maximum"`. |
| `JsonSchemaMultipleOf` | `(int)`, `(uint)`, `(long)`, `(ulong)`, `(float)`, `(double)`, `(decimal)` | All | Emits `"multipleOf"`. |

### Array Constraint Attributes

| Attribute | Constructors | Target | Emitted Keyword / Effect |
| :--- | :--- | :--- | :--- |
| `JsonSchemaItems` | `()`<br>`(Type type)` | All | Defines the `"items"` schema for an array or collection. Empty constructor emits `"any"` (or the type array when `UseAnyTypeArray` is `true`). |
| `JsonSchemaAdditionalItems` | `(bool allowed)`<br>`(Type type)` | All | When `false`, emits `"additionalItems": false`. When a `Type` is supplied, emits a sub-schema for `"additionalItems"`. |
| `JsonSchemaMinItems` | `(uint)`, `(ulong)`, `(ushort)`, `(byte)` | All | Emits `"minItems"`. |
| `JsonSchemaMaxItems` | `(uint)`, `(ulong)`, `(ushort)`, `(byte)` | All | Emits `"maxItems"`. |
| `JsonSchemaMinMaxItems` | `(min, max)` for `uint`, `ulong`, `ushort`, `byte` | All | Emits both `"minItems"` and `"maxItems"`. |

### Attribute Merging and Array Item Inheritance

When multiple attributes are applied to a single property or class, or combined via `JsonSchemaAttributeGroup`, their properties are merged into a unified `JsonSchemaAttribute`.

For array/collection properties (such as `List<string>` or `List<object>` with `[JsonSchemaItems(typeof(string))]`), item-level constraints applied directly on the collection property are automatically forwarded down to the generated `"items"` sub-schema and cleared from the outer array schema:

- `Format` and `AdditionalFormats`
- `MinLength` and `MaxLength`
- `Pattern`
- `Minimum`, `Maximum`, `ExclusiveMinimum`, `ExclusiveMaximum`, and `MultipleOf`

Example:

```csharp
[JsonSchemaRequired]
[JsonSchemaMinItems(1)]
[JsonSchemaItems(typeof(string))]
[JsonSchemaPattern("^[a-z0-9-]+$")]
public List<object> Tags { get; set; }
```

Here `minItems: 1` stays on the array schema while `pattern: "^[a-z0-9-]+$"` is placed inside the `"items"` schema.

### Reserved (Not Yet Implemented) Attributes

The following attribute classes exist in the `NetTools.Serialization.JsonSchemaAttributes` namespace as placeholders for future JSON Schema draft features and currently throw `NotImplementedException` (or `Exception`) if instantiated:

- `JsonSchemaAllOf`
- `JsonSchemaAnyOf`
- `JsonSchemaEnum` (enums are generated automatically from .NET `enum` types)
- `JsonSchemaNot`
- `JsonSchemaNotImplemented`
- `JsonSchemaObjectDependency`
- `JsonSchemaOneOf`
- `JsonSchemaPatternProperty`
- `JsonSchemaProperty`

---

## String Formats Reference

`NetTools.Serialization.JsonSchemaEnums.StringFormat` provides both standard JSON Schema formats and custom UI/validation formats. All format names serialize in lowercase, except `StringFormat.DateTime` which serializes as `"date-time"`.

Default string format validators treat `null` or empty strings as valid (use `[JsonSchemaRequired]` or `[JsonSchemaMinLength(1)]` to disallow empty strings).

| `StringFormat` Member | Serialized `"format"` | Default Validator Behavior |
| :--- | :--- | :--- |
| `None` | *(omitted)* | No format emitted or validated. |
| `Date` | `"date"` | Validates date strings using `DateTime.TryParse`. |
| `DateTime` | `"date-time"` | Validates date/time strings using `DateTime.TryParse`. |
| `Time` | `"time"` | Validates time strings using `DateTime.TryParse`. |
| `Duration` | `"duration"` | Validates duration strings using `TimeSpan.TryParse`. |
| `Email` | `"email"` | Validates using `System.Net.Mail.MailAddress`. |
| `HostName` | `"hostname"` | Validates via `Uri.TryCreate($"http://{value}", UriKind.Absolute, out _)`. |
| `IPv4` | `"ipv4"` | Requires 4 dot-separated segments and `IPAddress.TryParse`. |
| `IPv6` | `"ipv6"` | Requires more than 2 colon-separated segments and `IPAddress.TryParse`. |
| `Uri` | `"uri"` | Validates via `Uri.TryCreate(value, UriKind.RelativeOrAbsolute, out _)`. |
| `Alpha` | `"alpha"` | All characters satisfy `char.IsLetter`. |
| `Alphanumeric` | `"alphanumeric"` | All characters satisfy `char.IsLetterOrDigit`. |
| `Lowercase` | `"lowercase"` | All characters satisfy `char.IsLower`. |
| `Uppercase` | `"uppercase"` | All characters satisfy `char.IsUpper`. |
| `Numeric` | `"numeric"` | All characters satisfy `char.IsNumber`. |
| `Symbol` | `"symbol"` | All characters satisfy `char.IsSymbol`. |
| `Password` | `"password"` | Length > 7 and contains at least one letter, one digit, and one symbol (`char.IsSymbol`). Also hints UI renderers to mask input. |
| `Base64` | `"base64"` | Validates via `Convert.FromBase64String` (handles optional data-URI prefix before `,`). |
| `FileBase64` | `"filebase64"` | Same validation as `Base64`; hints UI renderers to offer a file upload control. |
| `PngImageBase64` | `"pngimagebase64"` | Same Base64 check by default; override via `IJsonSchemaStringValidators.PngImageBase64` for strict PNG header validation. |
| `FilePngImageBase64` | `"filepngimagebase64"` | Same validation as `PngImageBase64`; hints UI renderers to offer a PNG file upload control. |
| `FileBytes` | `"filebytes"` | Base64 validation for string values; on `byte[]` properties acts as a UI file-upload rendering hint. |
| `Color` | `"color"` | Checks known color names via `System.Drawing.Color.FromName` (override for `#RRGGBB` hex validation). |
| `Csv` | `"csv"` | Runs a compiled regex for comma-separated values. |
| `Html` | `"html"` | Basic check that value starts with `<` and ends with `>`. |
| `Xml` | `"xml"` | Basic check that value starts with `<` and ends with `>`. |
| `Json` | `"json"` | **Note:** `DefaultJsonSchemaStringValidators.Json` is `null` by default. Supply a custom `IJsonSchemaStringValidators` implementation with `Json` assigned when validating `StringFormat.Json`. |
| `Multiline` | `"multiline"` | Always returns `true`; hints UI renderers to display a multi-line textarea. |
| `RichText` | `"richtext"` | Always returns `true`; hints UI renderers to display a rich text editor. |
| `NoAutoComplete` | `"noautocomplete"` | UI rendering hint to disable browser autocomplete (commonly used via `[JsonSchemaAdditionalFormat(StringFormat.NoAutoComplete)]`). |

---

## Schema Validation

`JsonSchema` includes built-in validation against either a .NET type (schema generated on the fly) or a pre-generated schema dictionary. Every overload returns a `bool` indicating validity and populates `out List<string> details` with human-readable error messages when validation fails.

### Validation Overloads

| Overload | Target Data Type | Schema Source |
| :--- | :--- | :--- |
| `ValidateSchema<TSchema, TType>(TType obj, out List<string> details, JsonSchemaValidationOptions options = null, byte propertyDepth = 1)` | Any reference type (`class`) | Generated from `TSchema` |
| `ValidateSchema<TSchema>(IDictionary<string, object> obj, out List<string> details, JsonSchemaValidationOptions options = null, byte propertyDepth = 1)` | `IDictionary<string, object>` | Generated from `TSchema` |
| `ValidateSchema(IDictionary<string, object> obj, Type schemaType, out List<string> details, JsonSchemaValidationOptions options = null, byte propertyDepth = 1)` | `IDictionary<string, object>` | Generated from `schemaType` |
| `ValidateSchema(IDictionary<string, object> obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `IDictionary<string, object>` | Provided `schema` dictionary |
| `ValidateSchema(IList<object> obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `IList<object>` | Provided `schema` dictionary |
| `ValidateSchema(object[] obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `object[]` | Provided `schema` dictionary |
| `ValidateSchema(bool obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `bool` | Provided `schema` dictionary |
| `ValidateSchema(int obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `int` | Provided `schema` dictionary |
| `ValidateSchema(double obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `double` | Provided `schema` dictionary |
| `ValidateSchema(string obj, IDictionary<string, object> schema, out List<string> details, JsonSchemaValidationOptions options = null)` | `string` | Provided `schema` dictionary |

### JsonSchemaValidationOptions

Pass an optional `JsonSchemaValidationOptions` instance to relax specific validation checks (especially helpful when interoperating with `NetTools.Serialization.Json` extended parsing):

| Property | Type | Default | Description |
| :--- | :--- | :--- | :--- |
| `IgnoreEnumCasing` | `bool` | `false` | Matches enum string values case-insensitively (`StringComparison.OrdinalIgnoreCase`). |
| `IgnoreEnumSpaces` | `bool` | `false` | Strips spaces (`" "`), dots (`"."`), and hyphens (`"-"`) from input strings before comparing against enum values. |
| `AllowNumbersAsStrings` | `bool` | `false` | Allows numeric strings (such as `"42"` or `"19.99"`) to pass `integer` and `number` validation. |

Example:

```csharp
var validationOptions = new JsonSchemaValidationOptions
{
    IgnoreEnumCasing = true,
    IgnoreEnumSpaces = true,
    AllowNumbersAsStrings = true
};

var data = new Dictionary<string, object>
{
    { "id", "100" },
    { "status", "in progress" }
};

bool valid = generator.ValidateSchema(data, schema, out List<string> details, validationOptions);
if (!valid)
{
    foreach (var error in details)
    {
        Console.WriteLine(error);
    }
}
```

### Validation Behavior and Notes

- **Supported validation keywords:** `required`, `type` (`object`, `array`, `boolean`, `integer`, `number`, `string`), `properties`, `items`, `minItems`, `maxItems`, `minLength`, `maxLength`, `pattern`, `format`, `additionalFormats`, `minimum`, `exclusiveMinimum`, `maximum`, `exclusiveMaximum`, `multipleOf`, and `enum`.
- **Fail-fast reporting:** Validation stops at the first failing rule and populates `details` with the failure message.
- **Nested schemas:** To validate nested objects, generate the schema with `SchemaType = JsonSchemaType.Nested` and an appropriate `propertyDepth`. External `$ref` URI resolution during validation is not currently supported.
- **Property name casing:** Ensure the dictionary keys you validate match the casing generated by your `JsonSchemaOptions.AutoCamelCase` setting.

---

## Extensibility

### Custom String Format Validators (IJsonSchemaStringValidators)

Implement `IJsonSchemaStringValidators` to replace or tighten any string format check (for example, adding hex color validation, strict JSON parsing, or custom password complexity rules):

```csharp
using System;
using System.Net;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using NetTools.Serialization;
using NetTools.Serialization.JsonSchemaInterfaces;

public class CustomStringValidators : IJsonSchemaStringValidators
{
    public Func<string, bool> Alpha { get; set; } = s => string.IsNullOrEmpty(s) || Regex.IsMatch(s, "^[a-zA-Z]+$");
    public Func<string, bool> Alphanumeric { get; set; } = s => string.IsNullOrEmpty(s) || Regex.IsMatch(s, "^[a-zA-Z0-9]+$");
    public Func<string, bool> Password { get; set; } = s => string.IsNullOrEmpty(s) || s.Length >= 12;
    public Func<string, bool> Lowercase { get; set; } = s => string.IsNullOrEmpty(s) || s == s.ToLowerInvariant();
    public Func<string, bool> Uppercase { get; set; } = s => string.IsNullOrEmpty(s) || s == s.ToUpperInvariant();
    public Func<string, bool> Numeric { get; set; } = s => string.IsNullOrEmpty(s) || Regex.IsMatch(s, "^[0-9]+$");
    public Func<string, bool> Symbol { get; set; } = s => string.IsNullOrEmpty(s) || Regex.IsMatch(s, "^[^a-zA-Z0-9]+$");
    public Func<string, bool> Base64 { get; set; } = s =>
    {
        if (string.IsNullOrEmpty(s)) return true;
        try { Convert.FromBase64String(s); return true; } catch { return false; }
    };
    public Func<string, bool> Color { get; set; } = s => string.IsNullOrEmpty(s) || Regex.IsMatch(s, "^#([0-9a-fA-F]{3}|[0-9a-fA-F]{6})$");
    public Func<string, bool> Csv { get; set; } = s => true;
    public Func<string, bool> Date { get; set; } = s => string.IsNullOrEmpty(s) || DateTime.TryParse(s, out _);
    public Func<string, bool> DateTime { get; set; } = s => string.IsNullOrEmpty(s) || System.DateTime.TryParse(s, out _);
    public Func<string, bool> Time { get; set; } = s => string.IsNullOrEmpty(s) || TimeSpan.TryParse(s, out _);
    public Func<string, bool> Duration { get; set; } = s => string.IsNullOrEmpty(s) || TimeSpan.TryParse(s, out _);
    public Func<string, bool> Email { get; set; } = s =>
    {
        if (string.IsNullOrEmpty(s)) return true;
        try { _ = new MailAddress(s); return true; } catch { return false; }
    };
    public Func<string, bool> Hostname { get; set; } = s => string.IsNullOrEmpty(s) || Uri.CheckHostName(s) != UriHostNameType.Unknown;
    public Func<string, bool> Html { get; set; } = s => string.IsNullOrEmpty(s) || (s.StartsWith("<") && s.EndsWith(">"));
    public Func<string, bool> IPV4 { get; set; } = s => string.IsNullOrEmpty(s) || (s.Split('.').Length == 4 && IPAddress.TryParse(s, out _));
    public Func<string, bool> IPV6 { get; set; } = s => string.IsNullOrEmpty(s) || (s.Contains(':') && IPAddress.TryParse(s, out _));
    public Func<string, bool> Json { get; set; } = s =>
    {
        if (string.IsNullOrEmpty(s)) return true;
        try { using var doc = JsonDocument.Parse(s); return true; } catch { return false; }
    };
    public Func<string, bool> Multiline { get; set; } = s => true;
    public Func<string, bool> PngImageBase64 { get; set; } = s => true;
    public Func<string, bool> FileBytes { get; set; } = s => true;
    public Func<string, bool> RichText { get; set; } = s => true;
    public Func<string, bool> Uri { get; set; } = s => string.IsNullOrEmpty(s) || System.Uri.TryCreate(s, UriKind.RelativeOrAbsolute, out _);
    public Func<string, bool> Xml { get; set; } = s => string.IsNullOrEmpty(s) || (s.StartsWith("<") && s.EndsWith(">"));
}

var schemaGenerator = new JsonSchema(new JsonSchemaOptions { AutoCamelCase = true }, new CustomStringValidators());
```

### Custom Schema Object Parsers (IJsonSchemaObjectParser)

If you need a custom output format (such as targeting an older JSON Schema draft, OpenAPI schema dialect, or a bespoke UI form metadata structure), implement `IJsonSchemaObjectParser`:

```csharp
using System.Collections.Generic;
using NetTools.Serialization;
using NetTools.Serialization.JsonSchemaClasses;
using NetTools.Serialization.JsonSchemaInterfaces;

public class CustomSchemaParser : IJsonSchemaObjectParser
{
    public Dictionary<string, object> GetSchemaDictionaryFromJsonSchemaObject(JsonSchemaObject obj)
    {
        var result = new Dictionary<string, object>
        {
            { "type", obj.PrimitiveType?.GetName() ?? "object" }
        };

        if (obj.Attribute?.Title != null)
        {
            result["title"] = obj.Attribute.Title;
        }

        if (obj.Members != null && obj.Members.Count > 0)
        {
            var props = new Dictionary<string, object>();
            foreach (var member in obj.Members)
            {
                if (member.Attribute?.Hidden == true)
                {
                    continue;
                }
                props[member.Name] = GetSchemaDictionaryFromJsonSchemaObject(member);
            }
            result["properties"] = props;
        }

        return result;
    }
}

var customGenerator = new JsonSchema(new CustomSchemaParser());
var customSchema = customGenerator.FromType<Customer>(propertyDepth: 2);
```

You can also inspect the raw intermediate reflection tree directly via `customGenerator.GetJsonSchemaObject(typeof(Customer), 2)`.

---

## Enumerations Reference

### BasicType (`NetTools.Serialization.JsonSchemaEnums`)

| Member | Description |
| :--- | :--- |
| `Unknown` | Default value when no explicit type is set on an attribute. |
| `String` | JSON `"string"` type. |
| `Integer` | JSON `"integer"` type (whole numbers). |
| `Number` | JSON `"number"` type (integers or floating-point numbers). |
| `Object` | JSON `"object"` type (key/value map). |
| `Array` | JSON `"array"` type (ordered sequence). |
| `Boolean` | JSON `"boolean"` type (`true` or `false`). |
| `Null` | JSON `"null"` type. |
| `Any` | Custom type indicating any JSON value is permitted. |

### NamingConvention (`NetTools.Serialization.JsonSchemaEnums`)

| Member | Description |
| :--- | :--- |
| `Automatic` | Defers to the generator (`AutoCamelCase` applies if enabled). |
| `None` | Preserves the exact .NET member name casing. |
| `Lowercase` | Converts values to lowercase. |
| `Uppercase` | Converts values to uppercase. |

---

## License

**NetTools.Serialization.JsonSchema** is licensed under the [MIT License](https://tldrlegal.com/license/mit-license).

Copyright (c) [NetModules Ltd](https://netmodules.net/) | [GitHub](https://github.com/netmodules)
