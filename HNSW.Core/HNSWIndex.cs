public class HNSWIndex<T>(int m, int efConstruct, int efSearch, Func<T, T, double> distanceFunc)
{
    private int _maxLayer;
    private Vertex? _entryPoint;

    public List<T> Search(T item, int count)
    {
        if (_entryPoint == null)
        {
            return [];
        }
        
        var currentEntryPoint = _entryPoint;
        for (var layer = _maxLayer; layer >= 1; layer--)
        {
            currentEntryPoint = SearchLayer(item, currentEntryPoint, 1, layer)
                .First();
        }
        
        return SearchLayer(item, currentEntryPoint, efSearch, 0)
            .Take(count)
            .Select(v => v.Value)
            .ToList();
    }

    public void Insert(T item)
    {
        var newVertexMaxLayer = GetRandomLayer();
        var vertex = new Vertex(item, [], newVertexMaxLayer);
        vertex.Init();
        if (_entryPoint == null)
        {
            _entryPoint = vertex;
            return;
        }

        var currentEntryPoint = _entryPoint;
        for (var layer = _maxLayer; layer > newVertexMaxLayer; layer--)
        {
            currentEntryPoint = SearchLayer(item, currentEntryPoint, 1, layer)
                .First();
        }

        for (var layer = Math.Min(_maxLayer, newVertexMaxLayer); layer >= 0; layer--)
        {
            var neighbors = SearchLayer(item, currentEntryPoint, efConstruct, layer);

            foreach (var neighbor in neighbors)
            {
                vertex.Edges[layer].Add(new Edge(neighbor));
                neighbor.Edges[layer].Add(new  Edge(vertex));
                var maxEdges = layer == 0 ? 2 * m : m;
                if (neighbor.Edges[layer].Count > maxEdges)
                {
                    PruneEdges(neighbor, layer, maxEdges);
                }
            }
        }

        if (_maxLayer >= newVertexMaxLayer)
        {
            return;
        }
        
        _maxLayer = newVertexMaxLayer;
        _entryPoint = vertex;
    }

    private List<Vertex> SearchLayer(T targetValue, Vertex entryPoint, int ef, int layer)
    {
        var targetDistance = distanceFunc(targetValue, entryPoint.Value);
        var candidates = new PriorityQueue<Vertex, double>();
        candidates.Enqueue(entryPoint, targetDistance);
        var topResults = new PriorityQueue<Vertex, double>(ef);
        topResults.Enqueue(entryPoint, -targetDistance);
        var visited = new HashSet<Vertex> { entryPoint };

        while (candidates.Count > 0)
        {
            topResults.TryPeek(out _, out var worstDistance);
            worstDistance = -worstDistance;
            candidates.TryDequeue(out var candidate, out var candidateDistance);

            if (worstDistance < candidateDistance)
            {
                break;
            }

            foreach (var edge in candidate.Edges[layer].Where(e => visited.Add(e.Vertex)))
            {
                topResults.TryPeek(out _, out worstDistance);
                worstDistance = -worstDistance;
                var edgeDistance = distanceFunc(edge.Vertex.Value, targetValue);
                if (topResults.Count >= ef && worstDistance < edgeDistance)
                {
                    continue;
                }
                
                candidates.Enqueue(edge.Vertex, edgeDistance);
                topResults.Enqueue(edge.Vertex, -edgeDistance);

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
        var newEdges = vertex
            .Edges[level]
            .OrderBy(e => distanceFunc(vertex.Value, e.Vertex.Value))
            .Take(maxEdges)
            .ToList();

        vertex.Edges[level] = newEdges;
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