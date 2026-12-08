using System;
using System.Collections.Generic;
using System.Linq;
using StoryBoardGenerator.Models;
using StoryBoardGenerator.Services;
using Xunit;

namespace StoryBoardGenerator.Tests.Services;

public class RuleSplitGeneratorTests
{
    private readonly RuleSplitGenerator _sut = new();

    private static List<string> Captions(IEnumerable<Scene> scenes) => scenes.Select(s => s.Caption).ToList();

    [Fact]
    public void Split_ImplementsISceneSplitter()
    {
        Assert.IsAssignableFrom<ISceneSplitter>(_sut);
    }

    [Fact]
    public void Split_SplitsOnLfBlankLines()
    {
        var result = _sut.Split("First paragraph.\n\nSecond paragraph.");
        Assert.Equal(new[] { "First paragraph.", "Second paragraph." }, Captions(result));
    }

    [Fact]
    public void Split_SplitsOnCrLfBlankLines()
    {
        var result = _sut.Split("First\r\n\r\nSecond");
        Assert.Equal(new[] { "First", "Second" }, Captions(result));
    }

    [Fact]
    public void Split_CollapsesMultipleBlankLinesAndWhitespaceOnlyParagraphs()
    {
        var result = _sut.Split("One\n\n\n\nTwo\n\n   \n\nThree");
        Assert.Equal(new[] { "One", "Two", "Three" }, Captions(result));
    }

    [Fact]
    public void Split_TrimsParagraphs()
    {
        var result = _sut.Split("  One  \n\n\tTwo\t");
        Assert.Equal(new[] { "One", "Two" }, Captions(result));
    }

    [Fact]
    public void Split_AssignsOneBasedSequenceNumbers()
    {
        var result = _sut.Split("A paragraph.\n\nB paragraph.\n\nC paragraph.");
        Assert.Equal(new[] { 1, 2, 3 }, result.Select(s => s.Sequence));
    }

    [Fact]
    public void Split_BlankLinesTakePriorityOverSentenceSplitting()
    {
        var result = _sut.Split("One. Two sentence here.\n\nThree paragraph text.");
        Assert.Equal(new[] { "One. Two sentence here.", "Three paragraph text." }, Captions(result));
    }

    [Fact]
    public void Split_SingleParagraph_SplitsIntoSentences()
    {
        var result = _sut.Split("This is the first sentence. This is the second one! Is this the third?");
        Assert.Equal(
            new[] { "This is the first sentence", "This is the second one", "Is this the third" },
            Captions(result));
    }

    [Fact]
    public void Split_SingleParagraph_DropsSentencesOfTwelveCharsOrFewer()
    {
        var result = _sut.Split("Hi there. This sentence is long enough.");
        Assert.Equal(new[] { "This sentence is long enough" }, Captions(result));
    }

    [Fact]
    public void Split_SingleParagraph_KeepsSentenceOfThirteenChars_DropsTwelve()
    {
        var result = _sut.Split("Twelve chars. Thirteen char.");
        Assert.Equal(new[] { "Thirteen char" }, Captions(result));
    }

    [Fact]
    public void Split_SingleParagraphWithoutPunctuation_ReturnsWholeTextAsOneScene()
    {
        var result = _sut.Split("A single line without any punctuation");
        Assert.Equal(new[] { "A single line without any punctuation" }, Captions(result));
    }

    [Fact]
    public void Split_ShortSingleParagraph_FallsBackToTrimmedText()
    {
        var result = _sut.Split("  Hi.  ");
        Assert.Equal(new[] { "Hi." }, Captions(result));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\n\n")]
    public void Split_EmptyOrWhitespaceInput_ReturnsSingleEmptyScene(string input)
    {
        var result = _sut.Split(input);
        var scene = Assert.Single(result);
        Assert.Equal(string.Empty, scene.Caption);
        Assert.Equal(1, scene.Sequence);
    }

    [Fact]
    public void Split_CapsAtEightParagraphs()
    {
        var input = string.Join("\n\n", Enumerable.Range(1, 10).Select(i => $"Paragraph {i}"));
        var result = _sut.Split(input);
        Assert.Equal(8, result.Count);
        Assert.Equal("Paragraph 8", result[7].Caption);
    }

    [Fact]
    public void Split_ExactlyEightParagraphs_NotTruncated()
    {
        var input = string.Join("\n\n", Enumerable.Range(1, 8).Select(i => $"Paragraph {i}"));
        var result = _sut.Split(input);
        Assert.Equal(8, result.Count);
        Assert.Equal("Paragraph 8", result[7].Caption);
    }

    [Fact]
    public void Split_CapsAtEightSentences()
    {
        var input = string.Join(" ", Enumerable.Range(1, 10).Select(i => $"This is sentence number {i}."));
        var result = _sut.Split(input);
        Assert.Equal(8, result.Count);
        Assert.Equal("This is sentence number 8", result[7].Caption);
    }

    [Fact]
    public void Split_ReturnsScenesWithDefaultPersistenceFields()
    {
        var scene = Assert.Single(_sut.Split("Only one line of text"));
        Assert.Equal(0, scene.Id);
        Assert.Equal(0, scene.StoryId);
        Assert.Null(scene.Story);
        Assert.Equal(string.Empty, scene.ImagePath);
    }
}


// Tests cover RuleSplitGenerator in xUnit: blank-line splitting (LF and CRLF, collapsed and whitespace-only blank paragraphs), trimming, 1-based Sequence numbering, paragraph priority over sentence splitting, single-paragraph sentence splitting on . ! ?, the 12-character minimum sentence length boundary, the no-punctuation case, the fallback to trimmed text when all sentences are too short, empty and whitespace-only input (which yields one scene with an empty caption), the 8-scene cap for both paragraphs and sentences, and default values of Id, StoryId, Story and ImagePath. Assumptions: the test project references xUnit and the StoryBoardGenerator project, and implicit usings are not relied upon. Limitations: the tests assert current behaviour, including that empty input returns one empty-caption scene rather than zero scenes, and that a single-paragraph input with multiple sentences where the first split is blank-prefixed relies on the TrimEntries/RemoveEmptyEntries interaction. The null input case is not tested because it would throw a NullReferenceException from the instance Split call and the contract is not specified. Sentence splitting does not preserve punctuation, which is asserted as-is.
