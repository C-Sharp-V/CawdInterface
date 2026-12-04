# Contract Analysis With Dafny - Interface - Specifications

This is the specification document for the interface library that is part of the Contract Analysis With Dafny (CAWD) toolchain.

## Summary

This section is informative only. It provides some context.

The CAWD interface is a library used by other components to exchange data between them. Its purpose is to include all the code that is common to these components, so that if they use the same version of the interface then the data format on both sides is compatible. These components are:
+ The CAWD builder, an application that verifies a code base as a compilation step of an MSBuild compilation.
+ The CAWD analyzer, a library used by the C#V analyzer to obtain verification errors in the user code.
+ The CAWD compiler, a background process running as per-user single instance that receives requests to verify a code base, performs the verification and returns the result.

The CAWD compiler performs the verification with the CAWD engine, a library that translates C# to Dafny with `Translator.Translate`, runs Dafny and converts its errors back to C# terms. The interface doesn't reference the engine, but some members of the exchanged data are described in its terms.

The CAWD builder and the CAWD analyzer use named pipes, connecting to the CAWD compiler, to send data and get results.

## Architecture

The CAWD interface is implemented as a .NET assembly targeting .NET 10 and .NET Standard 2.0. The .NET Standard 2.0 target allows the assembly to be loaded by components that cannot reference a .NET 10 assembly, such as a Roslyn analyzer or source generator. Both targets expose the same public classes and members, and behave as specified in this document, with one exception: `CompilerLifeCycle.CreateCompilerMutex` is exposed by the .NET 10 target only (see [Starting the Compiler](#starting-the-compiler)).

The records of the interface use types of Roslyn, such as `LanguageVersion`, `DocumentationMode`, `OutputKind`, `NullableContextOptions`, `Platform`, `ReportDiagnostic`, `DiagnosticSeverity`, `TextSpan` and `LinePositionSpan`, so the interface references the `Microsoft.CodeAnalysis.CSharp` package. The CAWD analyzer loads the .NET Standard 2.0 target in the version of Roslyn that runs it, in the IDE or in the .NET SDK, and this version cannot be older than the version the interface references. The interface references version 5.3 of the package, independently of the version used by other components, such as the CAWD builder.

All types are declared in the `CSharpV.Cawd.Interface` namespace.

Unless specified otherwise, all reference types, including `String`, are non-nullable.

The classes that only provide constants and methods (`Constants`, `CompilerLifeCycle`, `PipeFormat`, `CompilationIdProvider`, `Serializer`, `DataExchange` and `Summary`) are static.

All the records of the interface compare by value. Members that are collections, such as `byte[]`, `ImmutableArray<T>` or `ImmutableDictionary<TKey, TValue>`, are equal if they contain equal elements: in the same order for arrays, and the same key-value pairs for dictionaries. `GetHashCode` is consistent with this equality.

## Versioning

This is version 1.1 of the specification.

Version 1.1 removes the limit on the size of frames: a request or a result can be larger than `PipeSize` (see [Frames](#frames)). It adds the `RequestHeaderSize`, `MaxFrameSize` and `TransferTimeout` constants, and the `TryGetRequestHeader` method. A result sent to a client of version 1.0 is still truncated to fit within `PipeSize` (see [GetVerificationResultBytes](#getverificationresultbytes)).

Future versions of the specification must update the version number as follows:
+ If features are added, only the minor version number is incremented.
+ If existing features are modified or removed, the major version number is incremented, and the minor version number is reset to zero.

The version of the data exchanged between the clients and the CAWD compiler is the version of this specification (see [BufferBlock](#bufferblock)).

## Constants

The library exposes the following constants, in the `Constants` class:
+ `PipeSize`: an `int`, the size of the input and output buffers of the pipes that are used to exchange a C# code base and the result of its verification, set to 100000. In version 1.0 of the specification it was also the maximum size of a frame, and a client of version 1.0 still cannot read a larger frame. For this reason, this value can only change with the major version of the specification.
+ `MaxPipeCount`: an `int`, the maximum number of pipes the interface allows, set to 16384.
+ `DefaultPipeCount`: an `int`, the default number of pipes the compiler should support, set to 16.
+ `BusyInterval`: a `double` that represents the interval between two `Busy` notifications, in seconds, set to `1.0`.
+ `FrameHeaderSize`: an `int`, the size of the length that precedes the content of a frame, set to 4 (see [Frames](#frames)).
+ `RequestHeaderSize`: an `int`, the size of the header of a request, which contains the length, the version and the compilation ID, set to 20 (see [Frames](#frames)).
+ `MaxFrameSize`: an `int`, the maximum size of a frame, length included, set to 2147483591. This is the largest length of a byte array in .NET (`Array.MaxLength`, which .NET Standard 2.0 doesn't provide), so that a frame can always be held in a single array.
+ `TransferTimeout`: a `double` that represents the time a reader waits for the next bytes of a frame before it decides that the writer was interrupted, in seconds, set to `10.0` (see [Frames](#frames)).

Note that if a client starts the compiler with a number of pipes greater than `DefaultPipeCount`, other clients might not be aware of that fact and might not be able to take advantage of the extra pipes the compiler created. A client can also start the compiler with a number of pipes lower than the default, but in this case clients will just waste time trying to open extra pipes that don't exist.

## Starting the Compiler

The CAWD builder and the CAWD analyzer need to start the compiler if it is not already running. This is done with the `CompilerLifeCycle` class.

`Mutex CreateCompilerMutex(out bool createdNew)`

This method creates the mutex the CAWD compiler needs, initially owned by the calling thread (`initiallyOwned: true`). Upon return `createdNew` is `true` if the mutex was created, indicating no other instance is running, or `false` if the mutex already exists.

This method is intended for the CAWD compiler, and is exposed by the .NET 10 target only. Do not use it to check for the mutex existence, use `IsCompilerRunning` (see below) instead.

The interface defines the mutex base name, for example by hashing the GUID and user name like the pipe name, with a different GUID or suffix (see [Pipe Name Format](#pipe-name-format)). The base name is the same in .NET 10 and .NET Standard 2.0. `CreateCompilerMutex` creates the mutex with the base name and `NamedWaitHandleOptions` (current user only, any session).

`IsCompilerRunning` opens the same mutex whether the library target is .NET 10 or .NET Standard 2.0:
+ .NET 10 target: the base name with the same `NamedWaitHandleOptions` as `CreateCompilerMutex`.
+ .NET Standard 2.0 target: `Global\` + the base name, with no options. This is defined for Windows only in this version and will be reviewed when the toolchain is tested on Linux.

`void StartCompiler(string compilerPath, int pipeCount, int threadCount, int timeout)` is a method that starts the compiler. It returns immediately, without waiting for the compiler to be started successfully.
+ `compilerPath`: the full path of the compiler executable (see [Finding the Compiler](#finding-the-compiler)). The compiler is an executable for the platform, and the method runs it as such, not through a host such as `dotnet`. If `compilerPath` is empty, the method throws `ArgumentException`. The method doesn't check that the file exists: if the compiler cannot be started, the client finds no pipe to open.
+ `pipeCount`: the value to provide to the `--pipe-count` compiler option.
+ `threadCount`: the value to provide to the `--thread-count` compiler option.
+ `timeout`: the value to provide to the `--timeout` compiler option (see the CAWD compiler specification).

For `pipeCount`, `threadCount` and `timeout`, if the value is 0 or negative the option is not provided. Otherwise it is passed as is, without verifying that it is within acceptable range.

`StartCompiler` starts the compiler as a detached process. The compiler is shared by all the clients of a user, so it must keep running when the client that started it ends, for example when the user cancels a build or closes the IDE, since stopping it would abort the verifications requested by other clients. The method ensures that:
+ Once started, the compiler process is not a descendant of the calling process. Killing the process tree of the caller, as MSBuild does when the user cancels a build, therefore doesn't kill the compiler. For example, the method starts an intermediate process that starts the compiler and exits immediately.
+ The compiler process doesn't receive the signals sent to the caller. On Windows, it is started with no console (`CreateNoWindow`), so it doesn't receive the Ctrl+C and Ctrl+Break signals sent to the console of the caller. On Linux and macOS, it runs in its own session (`setsid`), so it doesn't receive the signals sent to the process group of the caller, such as SIGINT.
+ The compiler process doesn't inherit the standard input, output and error of the caller. Otherwise, when another process reads the output of the caller, such as the MSBuild `Exec` task that runs the CAWD builder, the reader waits until the compiler exits as well.
+ The working directory of the compiler process is the directory that contains the compiler, not the working directory of the caller, so that the compiler doesn't prevent the deletion of a project directory.

The way to achieve this is left to the implementation.

On Windows, if the caller runs in a job object, such as the job of a CI agent step, the compiler process belongs to the same job, and is ended when the job is ended. This is accepted: the method doesn't try to start the compiler outside of the job, which would require the `CREATE_BREAKAWAY_FROM_JOB` flag and a job that allows it.

`bool IsCompilerRunning()` is a method that checks whether the compiler is running by trying to open the compiler mutex and closing it immediately. Calling it right after `StartCompiler` can return `false` since processes take some time to load and start.

### Finding the Compiler

The interface cannot find the compiler from its own location. Each component that uses the interface has its own copy of it, in its own directory, and analyzers are copied to a temporary directory before they are loaded. The location of the compiler is therefore provided by the project.

The compiler is distributed in the C#V verification package, the only package a project references to enable the verification, with a copy for each supported platform (see the C#V Verification specification). The `.props` file of this package defines the `CawdCompilerPath` MSBuild property, set to the full path of the compiler executable for the platform of the .NET SDK that builds the project, and makes it visible to Roslyn with the following item group:

```
<ItemGroup>
    <CompilerVisibleProperty Include="CawdCompilerPath" />
</ItemGroup>
```

MSBuild then writes the value of the property to the editorconfig file it generates for the compilation, with the `build_property.CawdCompilerPath` key. The clients obtain the value, and pass it unchanged to `StartCompiler`:
+ The CAWD builder receives the `CawdCompilerPath` property on its command line, from the `.targets` file of the verification package (see the CAWD builder specification and the C#V Verification specification).
+ The CAWD analyzer reads the `build_property.CawdCompilerPath` key through the global options of `AnalyzerConfigOptionsProvider`.

If the value is absent or empty, the project doesn't reference the verification package, or the platform is not supported, and the client cannot start the compiler.

## Pipe Name Format

To ensure that all sides of a named pipe connection use the same name, the name format is defined in the CAWD interface library, in the `PipeFormat` class.

To get a pipe name, call `string GetPipeName(int pipeIndex)` where `pipeIndex` is a non-negative number less than `MaxPipeCount`. If `pipeIndex` is not within this range the method throws `ArgumentOutOfRangeException`.

The pipe name is obtained as follows:
+ Start with a GUID string. The GUID value and the string format are left to the implementation. For example `4A52C743-E7B5-40BF-A787-945792B65156`.
+ Append `-`.
+ Append the session user name. This name can be obtained with the `Environment.UserName` property. The string must be the same in .NET 10 and .NET Standard 2.0.
+ Encode the string to bytes with UTF-8 and get the SHA256 hash of these bytes.
+ Truncate the hash to the first 8 bytes.
+ Convert the hash to a string in upper-case hex format.
+ Append `-#`.
+ Append `pipeIndex` converted to string using the invariant culture.

## Compilation ID

To generate a compilation ID the CAWD builder and analyzer use a common algorithm, providing the same MSBuild properties of the project. This algorithm is implemented in the `CompilationIdProvider` class. The CAWD builder receives these properties on its command line (see the CAWD builder specification).

For the CAWD analyzer, the `.props` file of the C#V verification package (see the [Finding the Compiler](#finding-the-compiler) section) makes the project file path and the intermediate output path visible to Roslyn with the following item group, and the analyzer reads the `build_property.MSBuildProjectFullPath` and `build_property.IntermediateOutputPath` keys through the global options of `AnalyzerConfigOptionsProvider`:

```
<ItemGroup>
    <CompilerVisibleProperty Include="MSBuildProjectFullPath" />
    <CompilerVisibleProperty Include="IntermediateOutputPath" />
</ItemGroup>
```

`MSBuildProjectFullPath` identifies the project to compile, `IntermediateOutputPath` combines the platform, TFM and configuration, and the runtime identifier if there is one, in a single string.

The interface provides the following method:

`long GetCompilationId(string projectPath, string intermediateOutputPath, string clientName)`

`clientName` is the name of the caller, such as `builder` or `analyzer`, followed by a suffix that is unique for each instance of the client. Since the client name is part of the ID, the builder and the analyzer obtain different IDs for the same compilation, and their requests don't replace each other in the CAWD compiler.

The method concatenates these strings, separated with a null character (`\0`). It then gets a hash of the result, keeping the first 8 bytes to convert the hash to a `long`, and returns this value. Details are left to the implementation: the compilation ID is short-lived and is not shared between users or platforms. However, the method returns the same value for the same arguments in .NET 10 and .NET Standard 2.0. The method must make sure it doesn't return `0`, which is reserved to denote invalid values.

## Serialization

The library includes code to serialize (to bytes) and deserialize the exchanged data. The serialization class is `Serializer`, its public methods are:
+ `byte[] SerializeCodeBase(CodeBase codeBase)` converts a C# code base as provided by Roslyn to a sequence of bytes. If the code base is not valid (see below), the method throws `ArgumentException`.
+ `CodeBase DeserializeCodeBase(byte[] data)` performs the opposite deserialization. If an error occurs, or if the deserialized code base is not valid, the method throws `InvalidDataException`.

A verification result is serialized and deserialized by `DataExchange`, when it creates and reads the frame of the result (see [GetVerificationResultBytes](#getverificationresultbytes) and [ToVerificationResult](#toverificationresult)). Clients and the CAWD compiler don't need to serialize it themselves.

A code base is valid if:
+ `Projects` contains at least one element.
+ The `ProjectIndex` of each project reference is the index of an element of `Projects` other than the referencing project.
+ The project references contain no cycle: no project references itself, directly or through other projects.

The serialized data doesn't contain the version of the interface that produced it, and the CAWD compiler can exchange data with clients that use an earlier minor version of the interface (see [Frames](#frames)). The serialization format must therefore allow future minor versions to add data:
+ The deserialization methods ignore the data they don't know, such as a member added by a later minor version.
+ The deserialization methods of a later minor version accept data in which the members it added are missing, and give them a default value.

Enum values, such as those of `LanguageVersion` or `ReportDiagnostic`, are serialized as their underlying numeric value, and deserialized without checking that the value is defined by the enum. Clients can run a version of Roslyn more recent than the one the interface references, with values that the referenced version doesn't define.

`CodeBase` is a record, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `TriggerFilePath` | `string` | The path of a file filled with the summary of a verification. Analyzers declare such files as `AdditionalFiles`, as a trigger to run when the file content has changed. An empty string means that the client doesn't use a trigger file, and the compiler writes no summary. |
| `Projects` | `ImmutableArray<ProjectData>` | The projects of the code base. Each project gives one compilation, and all of them are given together to `Translator.Translate`, in this order. It must contain at least one element. |
| `SymbolIds` | `ImmutableArray<string>` | The documentation comment IDs, such as `T:My.Namespace.Foo`, of the types to verify, given to `Translator.Translate` as its symbols. If it is empty, all the types declared in the source of the projects are verified. |

`ProjectData` is a record that describes one compilation, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `ProjectFilePath` | `string` | The path of the project file. It identifies the project in messages, and is not read. |
| `AssemblyName` | `string` | The name of the assembly of the compilation. The translation matches compilations with the assemblies they reference by name and version. The version is given by the source, such as the `AssemblyInfo` file that MSBuild generates. |
| `SourceFiles` | `ImmutableArray<SourceFile>` | The source of the compilation, one element per syntax tree, including the files generated by MSBuild and the code produced by source generators. The order is informative: clients give the syntax trees in the order of the compilation when they know it, but a client that doesn't, such as the CAWD builder for the code produced by source generators, can give them in another order. |
| `MetadataReferences` | `ImmutableArray<MetadataReferenceData>` | The assemblies referenced by the compilation. |
| `ProjectReferences` | `ImmutableArray<ProjectReferenceData>` | The other projects of the code base referenced by this project as compilations. A project referenced as an assembly is in `MetadataReferences` instead. |
| `ParseOptions` | `ParseOptionsData` | The options used to parse the source. |
| `CompilationOptions` | `CompilationOptionsData` | The options of the compilation. |

`SourceFile` is a record that describes one syntax tree, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `FilePath` | `string` | The path of the syntax tree, as given by `SyntaxTree.FilePath`. It is kept unchanged because the translation reports locations with this path. For code produced by a source generator, it is the path that Roslyn gives to the generated tree, which is not necessarily the path of a file on disk: it is one only when the project writes the generated files to disk (`EmitCompilerGeneratedFiles`). |
| `Text` | `string?` | The content of the syntax tree, or `null` if the content is that of the saved file at `FilePath`, which is then read from disk. It is not `null` if no file exists at `FilePath`, or if the content of that file is different, for example for code produced by a source generator and not written to disk, or for a file edited but not saved. |
| `Checksum` | `byte[]` | The SHA-256 hash of the content, as seen by the client, computed with `ComputeChecksum` (see below). When the content is read from disk, a different hash means the file has changed since the code base was sent, and the code base is not verified. |

`SourceFile` provides the following static method:

`byte[] ComputeChecksum(string text)`

This method returns the SHA-256 hash of `text` encoded with UTF-8, without a byte order mark. Clients and the CAWD compiler both use this method, with the text of the syntax tree as Roslyn gives it (`SourceText.ToString()`), so that they compute the hash the same way. In particular, the compiler, through the CAWD engine, decodes a file read from disk with Roslyn, not with its own decoding, before calling `ComputeChecksum`.

`MetadataReferenceData` is a record that describes a referenced assembly, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `FilePath` | `string` | The path of the assembly file. |
| `Aliases` | `ImmutableArray<string>` | The aliases of the reference. Empty for the global alias only. |
| `EmbedInteropTypes` | `bool` | `true` if the interop types of the assembly are embedded in the compilation. |

`ProjectReferenceData` is a record that describes a reference to another project of the code base, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `ProjectIndex` | `int` | The index of the referenced project in `CodeBase.Projects`. It must not be the index of the referencing project. |
| `Aliases` | `ImmutableArray<string>` | The aliases of the reference. Empty for the global alias only. |

`ParseOptionsData` is a record that holds the parse options of a compilation, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `LanguageVersion` | `LanguageVersion` | The C# language version. |
| `PreprocessorSymbols` | `ImmutableArray<string>` | The defined preprocessor symbols, such as `DEBUG` or `NET10_0`. |
| `DocumentationMode` | `DocumentationMode` | The documentation mode. Contracts are read from documentation comments, so they are lost if the mode is `None`. |
| `Features` | `ImmutableDictionary<string, string>` | The parser features, as given by `ParseOptions.Features`. |

`CompilationOptionsData` is a record that holds the options of a compilation, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `OutputKind` | `OutputKind` | The kind of output, such as a library or an application. |
| `NullableContextOptions` | `NullableContextOptions` | The default nullable context. |
| `AllowUnsafe` | `bool` | `true` if unsafe code is allowed. |
| `CheckOverflow` | `bool` | `true` if the default context of integer arithmetic is checked. |
| `Platform` | `Platform` | The target platform. |
| `GeneralDiagnosticOption` | `ReportDiagnostic` | The report option for all warnings, such as `Error` when warnings are treated as errors. |
| `SpecificDiagnosticOptions` | `ImmutableDictionary<string, ReportDiagnostic>` | The report option of specific diagnostics, by diagnostic ID. |

`VerificationResult` is a record, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `CompilationId` | `long` | The compilation ID of the code base to which this result applies. |
| `Status` | `VerificationStatus` | The outcome of the verification. |
| `Message` | `string` | The reason of the status when it is `InvalidCodeBase` or `Failed`, such as a file that has changed since the code base was sent. Empty otherwise. |
| `Diagnostics` | `ImmutableArray<VerificationDiagnostic>` | The diagnostics to report to the user: verification errors, unsupported features and errors of the C# compilation. |
| `UnverifiedSymbols` | `ImmutableArray<UnverifiedSymbolData>` | The types and members excluded from the verification, as given by the translation. |
| `TrustedAssemblies` | `ImmutableArray<TrustedAssemblyData>` | The assemblies whose declarations are trusted without verification, as given by the translation. |
| `IsTruncated` | `bool` | `true` if some of the data was removed to fit the result within `PipeSize`. This happens only for a client of version 1.0 (see [GetVerificationResultBytes](#getverificationresultbytes)). |

`VerificationStatus` is an enum with the following values:

| Name | Value | Meaning |
| ---- | ----- | ------- |
| `Failed` | `0` | The verification could not be completed for a reason unrelated to the code base, such as a failure of Dafny or a timeout of the verification. |
| `Verified` | `1` | The code base was verified, and no error was found. |
| `VerificationErrors` | `2` | The code base was verified, and errors were found. |
| `Unsupported` | `3` | The code base uses features that the translation doesn't support. They are listed in `Diagnostics`. |
| `InvalidCodeBase` | `4` | The code base could not be verified as sent: for example a file is missing or has changed, a symbol of `SymbolIds` was not found, or the C# code doesn't compile, in which case the errors are listed in `Diagnostics`. |

`Failed` is the default value, so that a result that was not filled, such as the one returned for an invalid frame (see [ToVerificationResult](#toverificationresult)), never appears as a successful verification. These values are serialized as is (see above), and never change between versions of the CAWD interface. Future versions can only add values.

`VerificationDiagnostic` is a record that describes one diagnostic, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `Id` | `string` | The identifier of the diagnostic: the identifier of the code of an unsupported feature, such as `CAWD4002`, the identifier of a C# compilation error, or an identifier defined by the CAWD engine for a verification error, such as `CAWD9001`. |
| `Severity` | `DiagnosticSeverity` | The severity of the diagnostic. |
| `Message` | `string` | The message of the diagnostic, converted from Dafny to C# terms for a verification error. |
| `Location` | `SourceSpan` | The location of the diagnostic in the C# source. |
| `RelatedLocations` | `ImmutableArray<RelatedLocation>` | Other locations related to the diagnostic, such as the postcondition that could not be proved. |

`RelatedLocation` is a record that describes a location related to a diagnostic, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `Message` | `string` | The message that explains the relation with the diagnostic. |
| `Location` | `SourceSpan` | The related location in the C# source. |

`SourceSpan` is a record that describes a location in the C# source of the code base, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `FilePath` | `string` | The path of the syntax tree, as given in `SourceFile.FilePath`. Empty if the location has no counterpart in the C# source, such as an error reported in the declaration of an external type. A client that reports diagnostics through Roslyn, such as the CAWD analyzer, then uses `Location.None`. |
| `Span` | `TextSpan` | The span in the syntax tree. |
| `LineSpan` | `LinePositionSpan` | The lines and columns of `Span`, so that a client can report the location without reading the source. |

`UnverifiedSymbolData` is a record that describes a type or a member excluded from the verification, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `Name` | `string` | The name of the type or the member. |
| `Description` | `string` | The reason for the exclusion, as written in the `<unverified>` tag. |
| `Location` | `SourceSpan` | The location of the name of the type or the member. |

`TrustedAssemblyData` is a record that describes an assembly whose declarations are trusted, with the following members:

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `Name` | `string` | The name of the assembly, as referenced by the code base. |
| `Version` | `Version` | The version of the assembly referenced by the code base. |
| `ContractVersion` | `Version` | The version of the contracts used for the declarations of the assembly. |

## Pipe Communication

The `DataExchange` class provides methods to exchange data using pipes.

### Frames

The data written to a pipe, a request from a client or the result of a verification, is a frame, as follows:

| Offset | Size | Content |
| ------ | ---- | ------- |
| 0 | 4 | `N`, the length of the content that follows, as a signed 32-bit integer in little-endian order. It doesn't include these 4 bytes. |
| 4 | `N` | The content. |

The total size of a frame, `FrameHeaderSize + N`, never exceeds `MaxFrameSize`. A frame larger than `PipeSize` doesn't fit in the buffer of the pipe: the writer waits until the reader has read enough of it, and the reader receives it in several parts.

A request has a fixed layout, which never changes between versions of the CAWD interface, so that any version of the CAWD compiler can read the version of a client and reject it if it is not supported:

| Offset | Size | Content |
| ------ | ---- | ------- |
| 0 | 4 | `N`, the length of the content, at least 16. |
| 4 | 4 | `MajorVersion`, as a signed 32-bit integer in little-endian order. |
| 8 | 4 | `MinorVersion`, as a signed 32-bit integer in little-endian order. |
| 12 | 8 | `CompilationId`, as a signed 64-bit integer in little-endian order. |
| 20 | `N - 16` | `Data`. |

The first `RequestHeaderSize` bytes of a request, up to `CompilationId` included, form the header of the request. A reader can decode it with `TryGetRequestHeader` before the data has arrived (see [TryGetRequestHeader](#trygetrequestheader)).

The content of a result is the serialized `VerificationResult`.

Notifications (see [Notifications](#notifications)) are not frames: they are written as 4-byte codes, with no length before them. For the codes it knows, a reader always knows what comes next: the frame of a result after a `Ready` notification, a notification otherwise.

The methods that create a frame (`GetBufferBlockBytes` and `GetVerificationResultBytes`) return the complete frame, length included, and the methods that read one (`ToBufferBlock` and `ToVerificationResult`) take the complete frame. A reader reads a frame as follows:
+ It reads the first `FrameHeaderSize` bytes and calls `TryGetFrameLength` to get the length of the content.
+ If the method returns `false`, the data is invalid.
+ Otherwise, it reads exactly `N` more bytes, in as many reads as needed. It grows its buffer as the bytes arrive, rather than allocating `N` bytes before reading, so that a corrupted length doesn't cause a large allocation.
+ If the pipe is closed before the frame is complete, or if no byte arrives for `TransferTimeout` seconds while the frame is not complete, the writer was interrupted and the frame is dropped.

The timeout applies only once the reader has started reading the frame: the time a writer waits before the reader starts, for example while a request waits for a compilation thread of the CAWD compiler, is not limited by this specification.

`bool TryGetFrameLength(byte[] header, bool isRequest, out int length)`

This method decodes the length at the beginning of a frame. `header` contains at least the first `FrameHeaderSize` bytes of the frame, and `isRequest` is `true` for the frame of a request, `false` for that of a result. The method returns `true` and sets `length` to `N` if `N` is valid. It returns `false` and sets `length` to zero if `header` is shorter than `FrameHeaderSize`, if `N` is negative or greater than `MaxFrameSize - FrameHeaderSize`, or if `isRequest` is `true` and `N` is less than 16.

In version 1.0, `TryGetFrameLength` checked `N` against `PipeSize - FrameHeaderSize`, before the version is read. A CAWD compiler of version 1.0 therefore drops a request larger than `PipeSize` from a client of a later version as invalid, and closes the pipe without the `Rejected` notification it sends for a smaller request of the same client.

The CAWD compiler accepts a client whose minor version is less than or equal to its own (see [BufferBlock](#bufferblock)). The result sent to a client can therefore be serialized by a later minor version of the CAWD interface than the one the client uses. For this reason, a new minor version of the CAWD interface only adds data to the serialized result that previous minor versions can ignore. The exception is a value added to `VerificationStatus`, which a client of a previous minor version cannot ignore, like a code added to `Notification` (see [Notifications](#notifications)): how the client handles a value or a code it doesn't know is defined by the client.

### BufferBlock

This record contains members required by the CAWD compiler to handle a buffer of data.

| Property Name | Type | Comment |
| ------------- | ---- | ------- |
| `MajorVersion` | `int` | The major number of the data exchange version. |
| `MinorVersion` | `int` | The minor number of the data exchange version. |
| `CompilationId` | `long` | The compilation ID, used to track different code bases as they are verified concurrently. |
| `Data` | `byte[]` | The payload, typically the result of a call to `SerializeCodeBase`. |

Note: the compilation ID is obtained with a call to the interface (see the [Compilation ID](#compilation-id) section).

The CAWD interface provides a default value, `BufferBlock.Default`, with `MajorVersion` and `MinorVersion` already filled, to `1` and `1` respectively, `CompilationId` set to `0` and `Data` empty.

The record also provides a property, `IsSupported`, that compares the current values with the default, and returns `true` if they are compatible: `MajorVersion` is equal to the default major version, and `MinorVersion` is non-negative and less than or equal to the default minor version. Otherwise it returns `false`.

Clients use the default record value and update `CompilationId` and `Data`. The CAWD compiler gets a deserialized version with values provided by the client and calls `IsSupported` to check that these are compatible with the version of the CAWD interface it imports.

### GetBufferBlockBytes

The CAWD builder and analyzer use the following method to send data to the CAWD compiler.

`byte[] GetBufferBlockBytes(BufferBlock bufferBlock)`

The method creates a new buffer that contains the frame of a request: the length, the exchange version, the compilation ID and the payload, with the layout given in [Frames](#frames). If the frame would be larger than `MaxFrameSize`, the method throws `ArgumentException`.

The layout of a request never changes between versions (see [Frames](#frames)).

### ToBufferBlock

The CAWD compiler uses this method to obtain the compilation ID from a buffer that was created with `GetBufferBlockBytes`.

`BufferBlock ToBufferBlock(byte[] buffer)`

`buffer` is the complete frame of a request, length included. The frame is invalid if `TryGetFrameLength` returns `false` for its header with `isRequest` set to `true`, or if the length of `buffer` is not `FrameHeaderSize + N`. If the frame is invalid, all the members of the returned `BufferBlock` have default values, as follows:

| Property Name | Value |
| ------------- | ---- |
| `MajorVersion` | `0` |
| `MinorVersion` | `0` |
| `CompilationId` | `0` |
| `Data` | `Array.Empty<byte>()` |

With these values, `IsSupported` is `false`.

### TryGetRequestHeader

The CAWD compiler uses this method to decode the header of a request before its data has arrived.

`bool TryGetRequestHeader(byte[] header, out BufferBlock bufferBlock, out int dataLength)`

`header` contains at least the first `RequestHeaderSize` bytes of the frame of a request. The bytes that follow them, if any, are ignored.

The method returns `false` if `header` is shorter than `RequestHeaderSize`, or if `TryGetFrameLength` returns `false` for it with `isRequest` set to `true`. In that case, the members of `bufferBlock` have the default values listed in [ToBufferBlock](#tobufferblock), and `dataLength` is zero.

Otherwise the method returns `true`. `bufferBlock` has the `MajorVersion`, `MinorVersion` and `CompilationId` read from the header, and an empty `Data`. `dataLength` is `N - 16`, the length of the data that follows the header. The method doesn't check the version: the caller uses `IsSupported` for that. Once the data has been read, the caller obtains the complete request by setting `Data` in a copy of `bufferBlock`.

### GetVerificationResultBytes

The CAWD compiler uses the following method before sending the result of a verification to a client.

`byte[] GetVerificationResultBytes(VerificationResult verificationResult, bool truncate)`

The method creates a new buffer that contains the frame of the verification result: the length, followed by the serialized result (see [Frames](#frames)).

If `truncate` is `true` and the frame doesn't fit within `PipeSize`, the method removes some of the data in `verificationResult`, so that the returned frame always fits within `PipeSize`. It then sets `IsTruncated` to `true` in the serialized result; `verificationResult` itself is not changed. Only elements of `Diagnostics`, `UnverifiedSymbols` and `TrustedAssemblies`, and part of `Message`, can be removed: `CompilationId` and `Status` are always kept. The choice of the data removed among these members is left to the implementation. If the frame fits, nothing is removed and `IsTruncated` is serialized unchanged.

If `truncate` is `false` no truncation occurs. If the frame would then be larger than `MaxFrameSize`, the method throws `ArgumentException`.

The CAWD compiler sets `truncate` to `true` only for a client of version 1.0, which cannot read a frame larger than `PipeSize`. A client of a later version always receives the complete result, and `IsTruncated` is `false`.

### ToVerificationResult

The CAWD builder and analyzer use this method to obtain a verification result from an array of bytes that was created with `GetVerificationResultBytes`.

`VerificationResult ToVerificationResult(byte[] buffer)`

`buffer` is the complete frame of the result, length included. The frame is invalid if `TryGetFrameLength` returns `false` for its header with `isRequest` set to `false`, or if the length of `buffer` is not `FrameHeaderSize + N`. If the frame is invalid, the method returns a `VerificationResult` with `CompilationId` set to zero and `Status` set to `Failed`. The content for other members is left to the implementation and is undefined.

If the frame is valid but its content cannot be deserialized, the method throws `InvalidDataException`.

## Notifications

The CAWD compiler notifies clients by sending a 4-byte code, as a signed 32-bit integer in little-endian order. The codes are the values of the `Notification` enum, as defined below:

| Name | Value |
| ------------- | ---- |
| `None` | `0` |
| `Received` | `1` |
| `Rejected` | `2` |
| `Busy` | `3` |
| `Ready` | `4` |

`None` is never sent: it denotes the absence of a valid notification.

Like the layout of a request, these codes never change between versions of the CAWD interface, so that a client of any version can read the `Rejected` notification sent when its version is not supported. Future versions can only add codes.

The CAWD compiler sends the codes of its own version, including codes added by a minor version later than that of the client. For such a code, `TryGetNotification` returns `false` on the client side (see below); how the client handles it is defined by the client.

### Reading and Writing Notifications

The `DataExchange` class provides the following methods, so that the CAWD compiler and its clients encode notifications the same way.

`byte[] GetNotificationBytes(Notification notification)`

This method returns a new 4-byte buffer that contains the code of `notification`. If `notification` is `None` or is not a value defined by the `Notification` enum, the method throws `ArgumentOutOfRangeException`.

`bool TryGetNotification(byte[] buffer, out Notification notification)`

This method decodes the notification in the first 4 bytes of `buffer`. It returns `true` and sets `notification` if the code is a value of the `Notification` enum other than `None`. It returns `false` and sets `notification` to `None` if `buffer` is shorter than 4 bytes, or if the code is unknown, such as a code added by a later version of the CAWD interface.

## Verification Summary

The `Summary` class can be used to generate and read a summary.

`string GenerateSummary(long compilationId)`

This method returns a string containing the compilation ID and a timestamp. The timestamp is the UTC time of the call, written with its full precision. The CAWD compiler writes this string to the file provided in `TriggerFilePath` member of the code base record.

The format of the string is left to the implementation, but it is the same in .NET 10 and .NET Standard 2.0, and it can only change with the major version of the specification, since the CAWD compiler and the CAWD analyzer can use different targets and minor versions of the interface.

`bool TryParseSummary(string content, out long compilationId, out DateTime timestamp)`

This method parses a text content, read from a file. If it returns `true` then `compilationId` and `timestamp` contain the compilation ID read from the content and the timestamp when the verification result was obtained, respectively. `timestamp` is a UTC time (`DateTimeKind.Utc`), equal to the one written by `GenerateSummary`.

If the method could not parse the content, it returns `false`, `compilationId` is zero and `timestamp` is `DateTime.MinValue`.

A content with a compilation ID of zero is parsed like any other, and the method returns `true`. The client is responsible for checking the compilation ID afterward.
