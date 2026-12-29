namespace AutoMapper.UnitTests;

public class MaxDepthTests
{
    public class Source
    {
        public int Level { get; set; }
        public IList<Source> Children { get; set; }
        public Source Parent { get; set; }

        public Source(int level)
        {
            Children = new List<Source>();
            Level = level;
        }

        public void AddChild(Source child)
        {
            Children.Add(child);
            child.Parent = this;
        }
    }

    public class Destination
    {
        public int Level { get; set; }
        public IList<Destination> Children { get; set; }
        public Destination Parent { get; set; }
    }

    private readonly Source _source;

    public MaxDepthTests()
    {
        var nest = new Source(1);

        nest.AddChild(new Source(2));
        nest.Children[0].AddChild(new Source(3));
        nest.Children[0].AddChild(new Source(3));
        nest.Children[0].Children[1].AddChild(new Source(4));
        nest.Children[0].Children[1].AddChild(new Source(4));
        nest.Children[0].Children[1].AddChild(new Source(4));

        nest.AddChild(new Source(2));
        nest.Children[1].AddChild(new Source(3));

        nest.AddChild(new Source(2));
        nest.Children[2].AddChild(new Source(3));

        _source = nest;
    }

    [Fact]
    public void Second_level_children_is_empty_with_max_depth_1()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<Source, Destination>().MaxDepth(1));
        var destination = config.CreateMapper().Map<Source, Destination>(_source);
        destination.Children.ShouldBeEmpty();
    }

    [Fact]
    public void Second_level_children_are_not_null_with_max_depth_2()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<Source, Destination>().MaxDepth(2));
        var destination = config.CreateMapper().Map<Source, Destination>(_source);
        foreach (var child in destination.Children)
        {
            2.ShouldBe(child.Level);
            child.ShouldNotBeNull();
            destination.ShouldBe(child.Parent);
        }
    }

    [Fact]
    public void Third_level_children_is_empty_with_max_depth_2()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<Source, Destination>().MaxDepth(2));
        var destination = config.CreateMapper().Map<Source, Destination>(_source);
        foreach (var child in destination.Children)
        {
            child.Children.ShouldBeEmpty();
        }
    }

    [Fact]
    public void Third_level_children_are_not_null_max_depth_3()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<Source, Destination>().MaxDepth(3));
        var destination = config.CreateMapper().Map<Source, Destination>(_source);
        foreach (var child in destination.Children)
        {
            child.Children.ShouldNotBeNull();
            foreach (var subChild in child.Children)
            {
                3.ShouldBe(subChild.Level);
                subChild.Children.ShouldNotBeNull();
                child.ShouldBe(subChild.Parent);
            }
        }
    }

    [Fact]
    public void Positional_record_constructor_mapping_respects_explicit_max_depth()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<RecursiveSource, PositionalRecordDestination>().MaxDepth(3));

        var destination = config.CreateMapper().Map<PositionalRecordDestination>(CreateRecursiveSource());
        var depth = destination.Depth(3);

        destination.Value.ShouldBe(1);
        depth.ShouldBeLessThanOrEqualTo(3);
    }

    [Fact]
    public void Positional_record_constructor_mapping_uses_default_max_depth()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<RecursiveSource, PositionalRecordDestination>());

        var destination = config.CreateMapper().Map<PositionalRecordDestination>(CreateRecursiveSource());
        var depth = destination.Depth(64);
        destination.Value.ShouldBe(1);
        depth.ShouldBeLessThanOrEqualTo(64);
    }

    [Fact]
    public void Constructor_mapping_respects_explicit_max_depth()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<RecursiveSource, ConstructorDestination>().MaxDepth(3));

        var destination = config.CreateMapper().Map<ConstructorDestination>(CreateRecursiveSource());
        var depth = destination.Depth(3);

        destination.Value.ShouldBe(1);
        depth.ShouldBeLessThanOrEqualTo(3);
    }

    [Fact]
    public void Constructor_mapping_uses_default_max_depth()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<RecursiveSource, ConstructorDestination>());

        var destination = config.CreateMapper().Map<ConstructorDestination>(CreateRecursiveSource());
        var depth = destination.Depth(64);
        destination.Value.ShouldBe(1);
        depth.ShouldBeLessThanOrEqualTo(64);
    }

    [Fact]
    public void ConstructUsing_respects_max_depth_when_reentering_mapper()
    {
        var config = new MapperConfiguration(cfg =>
            cfg.CreateMap<RecursiveSource, ConstructUsingDestination>()
                .MaxDepth(1)
                .ConstructUsing((source, context) => new(source.Value,
                    source.Child == null ? null : context.Mapper.Map<RecursiveSource, ConstructUsingDestination>(source.Child))));

        var destination = config.CreateMapper().Map<ConstructUsingDestination>(CreateRecursiveSource());

        destination.Depth(1).ShouldBe(1);
    }

    private static RecursiveSource CreateRecursiveSource()
    {
        var source = new RecursiveSource { Value = 1 };
        source.Child = source;
        return source;
    }

    public class RecursiveSource
    {
        public int Value { get; set; }
        public RecursiveSource Child { get; set; }
    }

    public record PositionalRecordDestination(int Value, PositionalRecordDestination Child)
    {
        public int Depth(int limit)
        {
            var depth = 0;
            var current = this;
            while (current != null && depth <= limit)
            {
                depth++;
                current = current.Child;
            }
            return depth;
        }
    }

    public class ConstructorDestination
    {
        public ConstructorDestination(int value, ConstructorDestination child)
        {
            Value = value;
            Child = child;
        }

        public int Value { get; }
        public ConstructorDestination Child { get; }

        public int Depth(int limit)
        {
            var depth = 0;
            var current = this;
            while (current != null && depth <= limit)
            {
                depth++;
                current = current.Child;
            }
            return depth;
        }
    }

    public class ConstructUsingDestination
    {
        public ConstructUsingDestination(int value, ConstructUsingDestination child)
        {
            Value = value;
            Child = child;
        }

        public int Value { get; }
        public ConstructUsingDestination Child { get; }

        public int Depth(int limit)
        {
            var depth = 0;
            var current = this;
            while (current != null && depth <= limit)
            {
                depth++;
                current = current.Child;
            }
            return depth;
        }
    }
}
