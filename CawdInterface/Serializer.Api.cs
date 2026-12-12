namespace CSharpV.Cawd.Interface;

using System;
using System.Collections.Immutable;
using System.IO;

/// <content>
/// Contains the entry points that serialize and deserialize data, and the validation of code bases.
/// </content>
public static partial class Serializer
{
    // The state of a project not visited yet is the default value, 0.
    private const int Visiting = 1;
    private const int Visited = 2;

    /// <summary>
    /// Serializes a code base.
    /// </summary>
    /// <param name="codeBase">The code base.</param>
    /// <returns>The serialized code base.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="codeBase"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="codeBase"/> is not valid: it contains no project, a project reference doesn't designate another project of the code base, or the project references contain a cycle.</exception>
    public static byte[] SerializeCodeBase(CodeBase codeBase)
    {
        Argument.ThrowIfNull(codeBase);

        string Error = GetCodeBaseError(codeBase);

        if (Error.Length > 0)
            throw new ArgumentException(Error, nameof(codeBase));

        ByteWriter Writer = new();
        WriteCodeBase(Writer, codeBase);

        return Writer.ToArray();
    }

    /// <summary>
    /// Deserializes a code base.
    /// </summary>
    /// <param name="data">The serialized code base.</param>
    /// <returns>The code base.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidDataException"><paramref name="data"/> cannot be deserialized, or the deserialized code base is not valid.</exception>
    public static CodeBase DeserializeCodeBase(byte[] data)
    {
        Argument.ThrowIfNull(data);

        CodeBase Result = Deserialize(data, ReadCodeBase);
        string Error = GetCodeBaseError(Result);

        return Error.Length > 0 ? throw new InvalidDataException(Error) : Result;
    }

    /// <summary>
    /// Serializes a verification result. Only <see cref="DataExchange"/> uses this method.
    /// </summary>
    /// <param name="verificationResult">The verification result.</param>
    /// <returns>The serialized verification result.</returns>
    internal static byte[] SerializeVerificationResult(VerificationResult verificationResult)
    {
        ByteWriter Writer = new();
        WriteVerificationResult(Writer, verificationResult);

        return Writer.ToArray();
    }

    /// <summary>
    /// Deserializes a verification result. Only <see cref="DataExchange"/> uses this method.
    /// </summary>
    /// <param name="data">The serialized verification result.</param>
    /// <returns>The verification result.</returns>
    /// <exception cref="InvalidDataException"><paramref name="data"/> cannot be deserialized.</exception>
    internal static VerificationResult DeserializeVerificationResult(byte[] data)
        => Deserialize(data, ReadVerificationResult);

    private static T Deserialize<T>(byte[] data, Func<ByteReader, T> read)
    {
        try
        {
            return read(new ByteReader(data));
        }
        catch (ArgumentException args)
        {
            // A constructor or an init accessor rejected a deserialized value.
            throw new InvalidDataException($"The data contains an invalid value: {args.Message}", args);
        }
    }

    private static string GetCodeBaseError(CodeBase codeBase)
    {
        ImmutableArray<ProjectData> ProjectList = codeBase.Projects;

        if (ProjectList.IsEmpty)
            return "The code base contains no project.";

        for (int i = 0; i < ProjectList.Length; i++)
            foreach (ProjectReferenceData Reference in ProjectList[i].ProjectReferences)
            {
                int Index = Reference.ProjectIndex;

                if (Index == i)
                    return $"Project {i} references itself.";

                if (Index < 0 || Index >= ProjectList.Length)
                    return $"Project {i} references project {Index}, which is not in the code base.";
            }

        return HasCycle(ProjectList) ? "The project references contain a cycle." : string.Empty;
    }

    private static bool HasCycle(ImmutableArray<ProjectData> projectList)
    {
        int[] StateList = new int[projectList.Length];

        for (int i = 0; i < projectList.Length; i++)
            if (IsInCycle(projectList, i, StateList))
                return true;

        return false;
    }

    private static bool IsInCycle(ImmutableArray<ProjectData> projectList, int index, int[] stateList)
    {
        if (stateList[index] == Visited)
            return false;

        if (stateList[index] == Visiting)
            return true;

        stateList[index] = Visiting;

        bool HasCycleBelow = false;
        foreach (ProjectReferenceData Reference in projectList[index].ProjectReferences)
            if (IsInCycle(projectList, Reference.ProjectIndex, stateList))
                HasCycleBelow = true;

        // A project that leads to a cycle stays marked as being visited, and HasCycle reports the cycle when it reaches that project.
        if (!HasCycleBelow)
            stateList[index] = Visited;

        return false;
    }
}
