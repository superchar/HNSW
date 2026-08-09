const int vectorsCount = 100;
const int vectorSize = 2;
const int maxVectorValue = 1000;
const int efConstruct = 10;
const int m = 4;
const int efSearch = 6;

var random = new Random();

var randomVectors = Enumerable.Range(0, 100)
    .Select(_ => Enumerable.Range(0, vectorSize)
        .Select(_ => random.Next(maxVectorValue))
        .ToList())
    .ToList();

var index = new HNSWIndex<List<int>>(m, efConstruct, efSearch, CosineDistance);

foreach (var randomVector in randomVectors)
{
    index.Insert(randomVector);
}

var targetVector = randomVectors.Last();
const int resultsCount = 10;
var results = index.Search(targetVector, resultsCount);

Console.WriteLine($"Target vector : {VectorToSting(targetVector)}");

Console.WriteLine($"Found vectors: {string.Join(" ", results.Select(VectorToSting))}");

return;

static string VectorToSting(List<int> vector) => $"[{string.Join(",", vector)}]";

static double CosineDistance(List<int> first, List<int> second)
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
