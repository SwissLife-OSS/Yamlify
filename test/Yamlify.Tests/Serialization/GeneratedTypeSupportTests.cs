using Yamlify.Serialization;
using Yamlify.Tests.Serialization;

namespace Yamlify.Tests.Serialization
{
    public class NumericModel
    {
        public decimal Price { get; set; }
        public ulong Large { get; set; }
        public byte Small { get; set; }
        public uint? Optional { get; set; }
    }

    public class CustomDictionary : Dictionary<string, string>;

    public class CustomList : List<CustomList>;

    public class CollectionModel
    {
        public CustomDictionary? Labels { get; set; }
        public CustomList? Tree { get; set; }
        public List<decimal> Prices { get; set; } = [];
        public List<List<int>> Matrix { get; set; } = [];
        public Dictionary<int, List<TimeSpan>> Schedules { get; set; } = [];
        public HashSet<Guid> Ids { get; set; } = [];
        public DayOfWeek[] Days { get; set; } = [];
        public IReadOnlyDictionary<string, NumericModel>? Numbers { get; set; }
    }

    public abstract class Shape
    {
        public string? Name { get; set; }
    }

    public class Circle : Shape
    {
        public int Size { get; set; }
    }

    public class Rectangle : Shape
    {
        public List<int> Size { get; set; } = [];
    }

    public class Square : Rectangle
    {
        public bool IsRounded { get; set; }
    }

    public class Drawing
    {
        public Shape? Main { get; set; }
        public List<Shape> Shapes { get; set; } = [];
    }

    public class ModelWithRequiredMembers
    {
        public required string Name { get; set; }

        [YamlIgnore]
        public required string Secret { get; set; }

        public required List<string> Tags { get; init; }

        public int Count { get; init; } = 5;
    }

    public class BaseWithAttributes
    {
        [YamlPropertyName("displayName")]
        [YamlPropertyOrder(-1)]
        public virtual string? Title { get; set; }

        [YamlIgnore]
        public virtual string? Hidden { get; set; }
    }

    public class DerivedWithOverrides : BaseWithAttributes
    {
        public int First { get; set; }
        public override string? Title { get; set; }
        public override string? Hidden { get; set; }
    }

    public class ModelWithKeywordNames
    {
        public string? @class { get; set; }
        public int @default { get; set; }
    }

    public class ModelWithGetterOnlyCollections
    {
        public List<string> Names { get; } = ["default"];
        public IDictionary<string, int> Ports { get; } = new Dictionary<string, int>();
        public CustomDictionary Labels { get; } = [];
        public IReadOnlyList<string> Fixed { get; } = ["fixed"];
        public List<string>? Missing { get; }
    }

    [YamlSerializable<ModelWithGetterOnlyCollections>]
    [YamlSerializable<NumericModel>]
    [YamlSerializable<CollectionModel>]
    [YamlSerializable<CustomDictionary>]
    [YamlSerializable<Drawing>]
    [YamlSerializable<Shape>]
    [YamlDerivedTypeMapping<Shape, Circle>("circle")]
    [YamlDerivedTypeMapping<Shape, Rectangle>("rectangle")]
    [YamlDerivedTypeMapping<Shape, Square>("square")]
    [YamlSerializable<ModelWithRequiredMembers>]
    [YamlSerializable<DerivedWithOverrides>]
    [YamlSerializable<ModelWithKeywordNames>]
    [YamlSerializable(typeof(NumericModel[]))]
    [YamlSerializable(typeof(DayOfWeek?))]
    public partial class GeneratedTypeSupportContext : YamlSerializerContext;

    /// <summary>
    /// Tests for types and members that need special handling in the generated code.
    /// </summary>
    public class GeneratedTypeSupportTests
    {
        private static readonly GeneratedTypeSupportContext Context = GeneratedTypeSupportContext.Default;

        [Fact]
        public void Numbers_OutsideTheRangeOfDoubleAndLong_KeepTheirPrecision()
        {
            var model = new NumericModel
            {
                Price = 1234567890.12345678901234567m,
                Large = ulong.MaxValue,
                Small = 255,
                Optional = uint.MaxValue
            };

            var yaml = YamlSerializer.Serialize(model, Context.NumericModel);
            var result = YamlSerializer.Deserialize(yaml, Context.NumericModel)!;

            Assert.Contains("price: 1234567890.12345678901234567", yaml);
            Assert.Equal(model.Price, result.Price);
            Assert.Equal(model.Large, result.Large);
            Assert.Equal(model.Small, result.Small);
            Assert.Equal(model.Optional, result.Optional);
        }

        [Fact]
        public void Collections_OfEverySupportedKind_RoundTrip()
        {
            var id = Guid.NewGuid();
            var model = new CollectionModel
            {
                Labels = new CustomDictionary { ["app"] = "web", ["version"] = "1.0" },
                Tree = [[], [[]]],
                Prices = [1.10m, 2m],
                Matrix = [[1, 2], [], [3]],
                Schedules = new Dictionary<int, List<TimeSpan>> { [1] = [TimeSpan.FromHours(2)] },
                Ids = [id],
                Days = [DayOfWeek.Monday, DayOfWeek.Friday],
                Numbers = new Dictionary<string, NumericModel> { ["a"] = new() { Price = 0.5m } }
            };

            var yaml = YamlSerializer.Serialize(model, Context.CollectionModel);
            var result = YamlSerializer.Deserialize(yaml, Context.CollectionModel)!;

            Assert.Equal(model.Labels, result.Labels);
            Assert.Equal(2, result.Tree!.Count);
            Assert.Single(result.Tree[1]);
            Assert.Equal(model.Prices, result.Prices);
            Assert.Equal(model.Matrix, result.Matrix);
            Assert.Equal(model.Schedules[1], result.Schedules[1]);
            Assert.Equal(model.Ids, result.Ids);
            Assert.Equal(model.Days, result.Days);
            Assert.Equal(0.5m, result.Numbers!["a"].Price);
        }

        [Fact]
        public void Deserialize_CollectionsWithoutSetter_ReplacesTheirItems()
        {
            var yaml = "names: [a, b]\nports:\n  http: 80\nlabels:\n  app: web\nfixed: [x]\nmissing: [y]\n";

            var result = YamlSerializer.Deserialize(yaml, Context.ModelWithGetterOnlyCollections)!;

            Assert.Equal(["a", "b"], result.Names);
            Assert.Equal(80, result.Ports["http"]);
            Assert.Equal("web", result.Labels["app"]);
            Assert.Equal(["fixed"], result.Fixed);
            Assert.Null(result.Missing);
        }

        [Fact]
        public void Deserialize_CollectionWithoutSetterIsNotInTheYaml_KeepsItsItems()
        {
            var result = YamlSerializer.Deserialize("ports: {}\n", Context.ModelWithGetterOnlyCollections)!;

            Assert.Equal(["default"], result.Names);
        }

        [Fact]
        public void RootValues_ThatAreNotObjects_RoundTrip()
        {
            NumericModel[] models = [new() { Small = 1 }, new() { Small = 2 }];

            var yaml = YamlSerializer.Serialize(models, Context.NumericModelArray);

            Assert.Equal([1, 2], YamlSerializer.Deserialize(yaml, Context.NumericModelArray)!.Select(model => model.Small));
            Assert.Equal(DayOfWeek.Friday, YamlSerializer.Deserialize("Friday", Context.GetTypeInfo<DayOfWeek?>()!));
            Assert.Null(YamlSerializer.Deserialize("null", Context.GetTypeInfo<DayOfWeek?>()!));
        }

        [Fact]
        public void DerivedTypes_WithTheSamePropertyNameButDifferentTypes_RoundTrip()
        {
            var drawing = new Drawing
            {
                Main = new Square { Name = "s", Size = [4], IsRounded = true },
                Shapes = [new Circle { Name = "c", Size = 3 }, new Rectangle { Name = "r", Size = [1, 2] }]
            };

            var yaml = YamlSerializer.Serialize(drawing, Context.Drawing);
            var result = YamlSerializer.Deserialize(yaml, Context.Drawing)!;

            Assert.Contains("$type: square", yaml);
            Assert.True(Assert.IsType<Square>(result.Main).IsRounded);
            Assert.Equal(3, Assert.IsType<Circle>(result.Shapes[0]).Size);
            Assert.Equal([1, 2], Assert.IsType<Rectangle>(result.Shapes[1]).Size);
        }

        [Fact]
        public void Deserialize_DiscriminatorAfterOtherProperties_FindsTheDerivedType()
        {
            var shape = YamlSerializer.Deserialize("size: [1, 2]\nname: r\n$type: rectangle\n", Context.Shape);

            Assert.Equal([1, 2], Assert.IsType<Rectangle>(shape).Size);
        }

        [Fact]
        public void Serialize_DerivedTypeThatIsNotRegistered_Throws()
        {
            var drawing = new Drawing { Main = new Triangle() };

            var exception = Assert.Throws<InvalidOperationException>(
                () => YamlSerializer.Serialize(drawing, Context.Drawing));

            Assert.Contains(nameof(Triangle), exception.Message);
        }

        [Fact]
        public void RequiredMembers_IncludingIgnoredOnes_AreSet()
        {
            var result = YamlSerializer.Deserialize("name: a\n", Context.ModelWithRequiredMembers)!;

            Assert.Equal("a", result.Name);
            Assert.Null(result.Secret);
            Assert.Empty(result.Tags);
            Assert.Equal(5, result.Count);
        }

        [Fact]
        public void Overrides_UseTheAttributesOfTheBaseProperty()
        {
            var yaml = YamlSerializer.Serialize(
                new DerivedWithOverrides { First = 1, Title = "t", Hidden = "h" },
                Context.DerivedWithOverrides);

            Assert.Equal("displayName: t\nfirst: 1\n", yaml.TrimEnd('\n') + "\n");
        }

        [Fact]
        public void MembersNamedLikeKeywords_RoundTrip()
        {
            var yaml = YamlSerializer.Serialize(
                new ModelWithKeywordNames { @class = "c", @default = 2 },
                Context.ModelWithKeywordNames);
            var result = YamlSerializer.Deserialize(yaml, Context.ModelWithKeywordNames)!;

            Assert.Equal("c", result.@class);
            Assert.Equal(2, result.@default);
        }

        [Fact]
        public void ContextInGlobalNamespace_IsGenerated()
        {
            var yaml = YamlSerializer.Serialize(new Circle { Size = 2 }, GlobalNamespaceContext.Default.Circle);

            Assert.Contains("size: 2", yaml);
        }

        private sealed class Triangle : Shape;
    }
}

[YamlSerializable<Circle>]
internal partial class GlobalNamespaceContext : YamlSerializerContext;
