namespace AutoMapper.UnitTests.Bug;

public class DeepNestingStackOverflow
{
    const int DefaultMaxDepth = 64;

    class Circular
    {
        public int Value { get; set; }
        public Circular Self { get; set; }
    }

    class RecursiveA
    {
        public int Value { get; set; }
        public RecursiveB Next { get; set; }
    }

    class RecursiveB
    {
        public int Value { get; set; }
        public RecursiveA Next { get; set; }
    }

    [Fact]
    public void Should_apply_default_max_depth_to_deeply_nested_self_reference()
    {
        var configuration = new MapperConfiguration(cfg => cfg.CreateMap<Circular, Circular>());
        var source = CreateDeepCircular(30_000);

        var destination = configuration.CreateMapper().Map<Circular>(source);

        var typeMap = configuration.ResolveTypeMap(typeof(Circular), typeof(Circular));
        typeMap.PreserveReferences.ShouldBeTrue();
        typeMap.MaxDepth.ShouldBe(DefaultMaxDepth);
        AssertValuesAndCount(destination, DefaultMaxDepth);
    }

    [Fact]
    public void Should_apply_default_max_depth_to_deeply_nested_mutual_references()
    {
        var configuration = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<RecursiveA, RecursiveA>();
            cfg.CreateMap<RecursiveB, RecursiveB>();
        });
        var source = CreateDeepMutualReferences(30_000);

        var destination = configuration.CreateMapper().Map<RecursiveA>(source);

        configuration.ResolveTypeMap(typeof(RecursiveA), typeof(RecursiveA)).MaxDepth.ShouldBe(DefaultMaxDepth);
        configuration.ResolveTypeMap(typeof(RecursiveB), typeof(RecursiveB)).MaxDepth.ShouldBe(DefaultMaxDepth);
        AssertValuesAndCount(destination, DefaultMaxDepth * 2);
    }

    [Fact]
    public void Should_preserve_self_reference_cycle_with_default_max_depth()
    {
        var configuration = new MapperConfiguration(cfg => cfg.CreateMap<Circular, Circular>());
        var source = new Circular { Value = 42 };
        source.Self = source;

        var destination = configuration.CreateMapper().Map<Circular>(source);

        destination.Value.ShouldBe(42);
        destination.Self.ShouldBeSameAs(destination);
    }

    [Fact]
    public void Should_preserve_mutual_reference_cycle_with_default_max_depth()
    {
        var configuration = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<RecursiveA, RecursiveA>();
            cfg.CreateMap<RecursiveB, RecursiveB>();
        });
        var sourceA = new RecursiveA { Value = 1 };
        var sourceB = new RecursiveB { Value = 2 };
        sourceA.Next = sourceB;
        sourceB.Next = sourceA;

        var destination = configuration.CreateMapper().Map<RecursiveA>(sourceA);

        destination.Value.ShouldBe(1);
        destination.Next.Value.ShouldBe(2);
        destination.Next.Next.ShouldBeSameAs(destination);
    }

    [Fact]
    public void Should_preserve_explicit_max_depth_and_reference_cycles()
    {
        const int maxDepth = 2;
        var configuration = new MapperConfiguration(cfg => cfg.CreateMap<Circular, Circular>().MaxDepth(maxDepth));
        var source = new Circular();
        source.Self = source;

        var destination = configuration.CreateMapper().Map<Circular>(source);

        configuration.ResolveTypeMap(typeof(Circular), typeof(Circular)).MaxDepth.ShouldBe(maxDepth);
        destination.Self.ShouldBeSameAs(destination);
    }

    [Fact]
    public void AssertConfigurationIsValid_does_not_detect_deep_nesting_vulnerability()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<Circular, Circular>());
        config.AssertConfigurationIsValid();
    }

    static Circular CreateDeepCircular(int depth)
    {
        var root = new Circular();
        var current = root;
        for (var value = 1; value <= depth; value++)
        {
            current.Self = new Circular { Value = value };
            current = current.Self;
        }
        return root;
    }

    static RecursiveA CreateDeepMutualReferences(int depth)
    {
        var root = new RecursiveA();
        var current = root;
        for (var value = 1; value <= depth; value += 2)
        {
            var nextA = new RecursiveA { Value = value + 1 };
            current.Next = new RecursiveB { Value = value, Next = nextA };
            current = nextA;
        }
        return root;
    }

    static void AssertValuesAndCount(Circular destination, int expectedCount)
    {
        var count = 0;
        var current = destination;
        while (current != null)
        {
            current.Value.ShouldBe(count);
            count++;
            current = current.Self;
        }
        count.ShouldBe(expectedCount);
    }

    static void AssertValuesAndCount(RecursiveA destination, int expectedCount)
    {
        object current = destination;
        var count = 0;
        while (current != null)
        {
            var value = current switch
            {
                RecursiveA a => a.Value,
                RecursiveB b => b.Value,
                _ => throw new InvalidOperationException()
            };
            value.ShouldBe(count);
            current = current switch
            {
                RecursiveA a => a.Next,
                RecursiveB b => b.Next,
                _ => throw new InvalidOperationException()
            };
            count++;
        }
        count.ShouldBe(expectedCount);
    }
}
