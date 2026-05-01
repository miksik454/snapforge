using FluentAssertions;
using SnapForge.Core.PostCapture.Annotations;

namespace SnapForge.Core.Tests.PostCapture;

public class AnnotationDocumentTests
{
    private static RectangleAnnotation Rect(int seed) => new(
        seed, seed, 10, 10,
        new AnnotationStroke(new AnnotationColor(255, 0, 0), 2));

    [Fact]
    public void Add_AppendsAnnotation()
    {
        var doc = new AnnotationDocument();
        var rect = Rect(1);

        doc.Add(rect);

        doc.Annotations.Should().ContainSingle().Which.Should().Be(rect);
        doc.CanUndo.Should().BeTrue();
        doc.CanRedo.Should().BeFalse();
    }

    [Fact]
    public void Undo_RemovesLastAddition()
    {
        var doc = new AnnotationDocument();
        var rect = Rect(1);
        doc.Add(rect);

        doc.Undo();

        doc.Annotations.Should().BeEmpty();
        doc.CanRedo.Should().BeTrue();
    }

    [Fact]
    public void Redo_ReappliesAddition()
    {
        var doc = new AnnotationDocument();
        var rect = Rect(1);
        doc.Add(rect);
        doc.Undo();

        doc.Redo();

        doc.Annotations.Should().ContainSingle().Which.Should().Be(rect);
    }

    [Fact]
    public void Add_AfterUndo_ClearsRedoStack()
    {
        var doc = new AnnotationDocument();
        doc.Add(Rect(1));
        doc.Undo();
        doc.Add(Rect(2));

        doc.CanRedo.Should().BeFalse();
    }

    [Fact]
    public void Remove_PreservesIndexForUndo()
    {
        var doc = new AnnotationDocument();
        var first = Rect(1);
        var second = Rect(2);
        var third = Rect(3);
        doc.Add(first);
        doc.Add(second);
        doc.Add(third);

        doc.Remove(second);
        doc.Undo();

        doc.Annotations.Should().Equal(first, second, third);
    }

    [Fact]
    public void Clear_RemovesAll_ButCanBeUndone()
    {
        var doc = new AnnotationDocument();
        doc.Add(Rect(1));
        doc.Add(Rect(2));

        doc.Clear();
        doc.Annotations.Should().BeEmpty();

        doc.Undo();
        doc.Annotations.Should().HaveCount(2);
    }

    [Fact]
    public void Undo_OnEmpty_IsNoop()
    {
        var doc = new AnnotationDocument();
        var act = () => doc.Undo();
        act.Should().NotThrow();
        doc.Annotations.Should().BeEmpty();
    }
}
