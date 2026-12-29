using System.Dynamic;

namespace AutoMapper.UnitTests.Bug;

public class RecursiveIncludeMaxDepth
{
    public abstract class Source
    {
        public Source Next { get; set; }
    }

    public sealed class DerivedSource : Source;

    public abstract class Destination
    {
        public Destination Next { get; set; }
    }

    public sealed class DerivedDestination : Destination;

    [Fact]
    public void Include_propagates_max_depth_to_derived_map()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<Source, Destination>().Include<DerivedSource, DerivedDestination>();
            cfg.CreateMap<DerivedSource, DerivedDestination>();
        });

        var destination = config.CreateMapper().Map<Source, Destination>(CreateSource(100));

        Count(destination).ShouldBeLessThanOrEqualTo(64);
    }

    [Fact]
    public void IncludeBase_propagates_max_depth_to_derived_map()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<Source, Destination>();
            cfg.CreateMap<DerivedSource, DerivedDestination>().IncludeBase<Source, Destination>();
        });

        var destination = config.CreateMapper().Map<Source, Destination>(CreateSource(100));

        Count(destination).ShouldBeLessThanOrEqualTo(64);
    }

    [Fact]
    public void Explicit_derived_max_depth_is_preserved()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.CreateMap<Source, Destination>().Include<DerivedSource, DerivedDestination>();
            cfg.CreateMap<DerivedSource, DerivedDestination>().MaxDepth(2);
        });

        var destination = config.CreateMapper().Map<Source, Destination>(CreateSource(10));

        Count(destination).ShouldBe(2);
    }

    private static Source CreateSource(int depth)
    {
        var root = new DerivedSource();
        var current = root;
        for (var index = 1; index < depth; index++)
        {
            current.Next = new DerivedSource();
            current = (DerivedSource)current.Next;
        }
        return root;
    }

    private static int Count(Destination destination)
    {
        var count = 0;
        while (destination != null)
        {
            count++;
            destination = destination.Next;
        }
        return count;
    }
}

public class MapCoreStackGuard
{
    [Fact]
    public void Runtime_typed_object_members_map_deep_graphs()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<ObjectSource, ObjectDestination>()
            .ForMember(destination => destination.Next, options => options.MapAtRuntime()));
        var source = new ObjectSource();
        var destination = new ObjectDestination();
        BuildCycle(source, destination, 300);

        config.CreateMapper().Map(source, destination);

        Count(destination).ShouldBe(300);
    }

    [Fact]
    public void Runtime_typed_interface_members_map_deep_graphs()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<InterfaceSource, InterfaceDestination>()
            .ForMember(destination => destination.Next, options => options.MapAtRuntime()));
        var source = new InterfaceSource();
        var destination = new InterfaceDestination();
        BuildCycle(source, destination, 300);

        config.CreateMapper().Map(source, destination);

        Count(destination).ShouldBe(300);
    }

    [Fact]
    public void Nested_string_dictionaries_map_deep_graphs()
    {
        var source = new Dictionary<string, object>();
        var destination = new StringDictionaryDestination();
        BuildCycle(source, destination, 300);

        new MapperConfiguration(_ => { }).CreateMapper().Map(source, destination);

        Count(destination).ShouldBe(300);
    }

    [Fact]
    public void Nested_expando_objects_map_deep_graphs()
    {
        dynamic source = new ExpandoObject();
        var destination = new ExpandoDestination();
        BuildCycle((IDictionary<string, object>)source, destination, 300);

        new MapperConfiguration(_ => { }).CreateMapper().Map<ExpandoObject, ExpandoDestination>(source, destination);

        Count(destination).ShouldBe(300);
    }

    [Fact]
    public void Recursive_convert_using_delegation_is_guarded()
    {
        var config = new MapperConfiguration(cfg => cfg.CreateMap<RecursiveSource, RecursiveDestination>()
            .ConvertUsing((source, _, context) => context.Mapper.Map<RecursiveDestination>(source)));

        Should.Throw<InsufficientExecutionStackException>(() =>
            config.CreateMapper().Map<RecursiveDestination>(new RecursiveSource()));
    }

    private static void BuildCycle(ObjectSource source, ObjectDestination destination, int depth)
    {
        for (var index = 1; index < depth; index++)
        {
            var nextSource = new ObjectSource();
            var nextDestination = new ObjectDestination();
            source.Next = nextSource;
            destination.Next = nextDestination;
            source = nextSource;
            destination = nextDestination;
        }
    }

    private static void BuildCycle(InterfaceSource source, InterfaceDestination destination, int depth)
    {
        for (var index = 1; index < depth; index++)
        {
            var nextSource = new InterfaceSource();
            var nextDestination = new InterfaceDestination();
            source.Next = nextSource;
            destination.Next = nextDestination;
            source = nextSource;
            destination = nextDestination;
        }
    }

    private static void BuildCycle(Dictionary<string, object> source, StringDictionaryDestination destination, int depth)
    {
        for (var index = 1; index < depth; index++)
        {
            var nextSource = new Dictionary<string, object>();
            var nextDestination = new StringDictionaryDestination();
            source["Next"] = nextSource;
            destination.Next = nextDestination;
            source = nextSource;
            destination = nextDestination;
        }
    }

    private static void BuildCycle(IDictionary<string, object> source, ExpandoDestination destination, int depth)
    {
        for (var index = 1; index < depth; index++)
        {
            IDictionary<string, object> nextSource = new ExpandoObject();
            var nextDestination = new ExpandoDestination();
            source["Next"] = nextSource;
            destination.Next = nextDestination;
            source = nextSource;
            destination = nextDestination;
        }
    }

    private static int Count(ObjectDestination destination)
    {
        var count = 0;
        object current = destination;
        while (current != null)
        {
            count++;
            current = ((ObjectDestination)current).Next;
        }
        return count;
    }

    private static int Count(InterfaceDestination destination)
    {
        var count = 0;
        INode current = destination;
        while (current != null)
        {
            count++;
            current = current.Next;
        }
        return count;
    }

    private static int Count(StringDictionaryDestination destination)
    {
        var count = 0;
        object current = destination;
        while (current != null)
        {
            count++;
            current = ((StringDictionaryDestination)current).Next;
        }
        return count;
    }

    private static int Count(ExpandoDestination destination)
    {
        var count = 0;
        object current = destination;
        while (current != null)
        {
            count++;
            current = ((ExpandoDestination)current).Next;
        }
        return count;
    }

    public sealed class ObjectSource
    {
        public object Next { get; set; }
    }

    public sealed class ObjectDestination
    {
        public object Next { get; set; }
    }

    public interface INode
    {
        INode Next { get; set; }
    }

    public sealed class InterfaceSource : INode
    {
        public INode Next { get; set; }
    }

    public sealed class InterfaceDestination : INode
    {
        public INode Next { get; set; }
    }

    public sealed class StringDictionaryDestination
    {
        public object Next { get; set; }
    }

    public sealed class ExpandoDestination
    {
        public object Next { get; set; }
    }

    public sealed class RecursiveSource;
    public sealed class RecursiveDestination;
}
