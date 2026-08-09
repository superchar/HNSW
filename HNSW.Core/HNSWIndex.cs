public class HNSWIndex<T>(int m, int efConstruct, int efSearch, Func<T, T, double> distanceFunc)
{
    private Vertex? _entryPoint;
    private int _maxLayer;

    public List<T> Search(T item, int count)
    {
        if (_entryPoint == null)
        {
            return [];
        }

        var currentEntyPoint = _entryPoint;

        for (var level = _maxLayer; level >= 1; level--)
        {
            var nearest = SearchLayer(item, currentEntyPoint, 1, level);
            currentEntyPoint = nearest.First();
        }

        var candidates = SearchLayer(item, currentEntyPoint, efSearch, 0);

        return candidates
            .Take(count)
            .Select(c => c.Value)
            .ToList();
    }

    public void Insert(T item)
    {
        var maxLayer = GetRandomLayer();
        var targetVertex = new Vertex(item, [], maxLayer);
        targetVertex.Init();

        if (_entryPoint == null || _maxLayer < maxLayer)
        {
            _maxLayer = maxLayer;
            _entryPoint = targetVertex;
            return;
        }

        var currentEntryPoint = _entryPoint;

        for (var level = _maxLayer; level > maxLayer; level--)
        {
            var nearest = SearchLayer(item, currentEntryPoint, 1, level);
            currentEntryPoint = nearest.First();
        }

        for (var level = Math.Min(_maxLayer, maxLayer); level >= 0; level--)
        {
            var candidates = SearchLayer(item, currentEntryPoint, efConstruct, level);

            var selectedNeighbors = candidates
                .Take(m)
                .ToList();

            foreach (var neighbor in selectedNeighbors)
            {
                targetVertex.Edges[level].Add(new Edge(neighbor));
                neighbor.Edges[level].Add(new Edge(targetVertex));

                var maxEdges = level == 0 ? m * 2 : m;

                if (neighbor.Edges[level].Count > maxEdges)
                {
                    PruneEdges(neighbor, level, maxEdges);
                }
            }

            currentEntryPoint = candidates.First();
        }

        if (maxLayer <= _maxLayer)
        {
            return;
        }

        _maxLayer = maxLayer;
        _entryPoint = targetVertex;
    }

    private List<Vertex> SearchLayer(T targetValue, Vertex entryPoint, int ef, int layer)
    {
        var targetDistance = distanceFunc(targetValue, entryPoint.Value);
        var candidates = new PriorityQueue<Vertex, double>();
        candidates.Enqueue(entryPoint, targetDistance);
        var topResults = new PriorityQueue<Vertex, double>();
        topResults.Enqueue(entryPoint, -targetDistance);
        var visited = new HashSet<Vertex> { entryPoint };

        while (candidates.Count > 0)
        {
            candidates.TryDequeue(out var currentCandidate, out var currentCandidateDistance);
            topResults.TryPeek(out _, out var worstDistance);
            worstDistance = -worstDistance;
            if (worstDistance < currentCandidateDistance)
            {
                break;
            }

            foreach (var edge in currentCandidate.Edges[layer].Where(v => visited.Add(v.Vertex)))
            {
                var vertexDistance = distanceFunc(targetValue, edge.Vertex.Value);
                topResults.TryPeek(out _, out worstDistance);
                worstDistance = -worstDistance;
                if (topResults.Count <= ef || vertexDistance < worstDistance)
                {
                    topResults.Enqueue(edge.Vertex, -vertexDistance);
                    candidates.Enqueue(edge.Vertex, vertexDistance);
                }

                if (topResults.Count > ef)
                {
                    topResults.Dequeue();
                }
            }
        }

        var result = new List<Vertex>();
        while (topResults.Count > 0)
        {
            result.Add(topResults.Dequeue());
        }

        result.Reverse();
        return result;
    }

    private void PruneEdges(Vertex vertex, int level, int maxEdges)
    {
        var prunedEdges = vertex.Edges[level]
            .OrderBy(e => distanceFunc(vertex.Value, e.Vertex.Value))
            .Take(maxEdges)
            .ToList();

        vertex.Edges[level].Clear();
        vertex.Edges[level].AddRange(prunedEdges);
    }

    private int GetRandomLayer() => (int)(-Math.Log(1.0 - Random.Shared.NextDouble()) / Math.Log(m));

    private record Vertex(T Value, List<List<Edge>> Edges, int MaxLayer)
    {
        public void Init()
        {
            for (var i = 0; i <= MaxLayer; i++)
            {
                Edges.Add([]);
            }
        }
    }

    private record Edge(Vertex Vertex);
}