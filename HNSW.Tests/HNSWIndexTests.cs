using FluentAssertions;

namespace HNSW.Tests;

public class HNSWIndexTests
{
    private const int M = 5;
    private const int EfConstruct = 10;
    private const int EfSearch = 15;
    private const int VectorSize = 10;

    private HNSWIndex<List<int>> _hnswIndex;

    [SetUp]
    public void Setup() => _hnswIndex = new HNSWIndex<List<int>>(M, EfConstruct, EfSearch, CosineDistance);
    
    [Test]
    public void Insert_CorrectlyInsertsVectors()
    {
        const int vectorsCount = 5;
        var vectors = GetRandomVectors(vectorsCount);

        foreach (var vector in vectors)
        {
            _hnswIndex.Insert(vector);
        }

        foreach (var vector in vectors)
        {
            var result = _hnswIndex.Search(vector, 1);
            result.Should().HaveCount(1);
            result[0].Should().BeEquivalentTo(vector);
        }
    }
    
    [Test]
    public void Insert_CorrectlyInsertsSingleVector()
    {
        var vector = GetRandomVectors(1)[0];

        _hnswIndex.Insert(vector);

        var result = _hnswIndex.Search(vector, 1);
        result.Should().HaveCount(1);
        result[0].Should().BeEquivalentTo(vector);
    }
    
    [Test]
    public void Search_FindsMostSuitableVector()
    {
        const int vectorsCount = 5;
        var vectors = GetRandomVectors(vectorsCount);
        foreach (var vector in vectors)
        {
            _hnswIndex.Insert(vector);
        }
        var targetVector = vectors[0];
        
        var result = _hnswIndex.Search(targetVector, 1);
        
        result.Should().HaveCount(1);
        result[0].Should().BeEquivalentTo(targetVector);
    }

    [Test]
    public void Search_EmptyIndex_ReturnsEmptyResult()
    {
        var randomVector = GetRandomVectors(1)[0];
        
        var result = _hnswIndex.Search(randomVector, 1);
        
        result.Should().BeEmpty();
    }

    private static List<List<int>> GetRandomVectors(int count)
    {
        var random = new Random();
        return Enumerable.Range(0, count)
            .Select(_ => Enumerable.Range(0, VectorSize)
                .Select(_ => random.Next(100))
                .ToList())
            .ToList();
    }
    
    private static double CosineDistance(List<int> first, List<int> second)
    {
        if (first.Count != second.Count)
        {
            throw new ArgumentException("Vectors must be of equal length.");
        }

        long dotProduct = 0;
        long sumSqA = 0;
        long sumSqB = 0;

        for (var i = 0; i < first.Count; i++)
        {
            var a = first[i];
            var b = second[i];

            dotProduct += a * b;
            sumSqA += a * a;
            sumSqB += b * b;
        }

        if (sumSqA == 0 || sumSqB == 0)
        {
            return 0.0;
        }

        var similarity = dotProduct / (Math.Sqrt(sumSqA) * Math.Sqrt(sumSqB));
    
        return 1.0 - similarity;
    }
}