namespace Harv.Edc.BuildingBlocks.Mapping;

public interface IMapper<in TSource, out TDestination>
{
    TDestination Map(TSource source);
}
