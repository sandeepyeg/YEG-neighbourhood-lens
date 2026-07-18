namespace YegLens.Contracts.Map;

public record MapNeighbourhoodItem(
    string Id,
    string Slug,
    string Name,
    string Ward,
    bool IsResidential,
    double CentroidLat,
    double CentroidLng);

public record MapAmenityItem(
    string Id,
    string Name,
    string Type,
    double Lat,
    double Lng);

public record MapBboxRequest(
    double MinLat,
    double MinLng,
    double MaxLat,
    double MaxLng,
    List<string>? Layers);
