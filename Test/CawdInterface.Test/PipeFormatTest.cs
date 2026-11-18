namespace CSharpV.Cawd.Interface.Test;

using System;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;

[TestFixture]
internal class PipeFormatTest
{
    [TestCase(0)]
    [TestCase(5)]
    [TestCase(Constants.MaxPipeCount - 1)]
    public void TestGetPipeName(int pipeIndex)
    {
        byte[] Hash = SHA256.HashData(Encoding.UTF8.GetBytes($"4A52C743-E7B5-40BF-A787-945792B65156-{Environment.UserName}"));
        string Expected = $"{Convert.ToHexString(Hash, 0, 8)}-#{pipeIndex}";

        string PipeName = PipeFormat.GetPipeName(pipeIndex);

        Assert.That(PipeName, Is.EqualTo(Expected));
    }

    [TestCase(-1)]
    [TestCase(Constants.MaxPipeCount)]
    public void TestGetPipeNameOutOfRange(int pipeIndex)
        => Assert.That(() => PipeFormat.GetPipeName(pipeIndex), Throws.TypeOf<ArgumentOutOfRangeException>().With.Property(nameof(ArgumentException.ParamName)).EqualTo("pipeIndex"));
}
