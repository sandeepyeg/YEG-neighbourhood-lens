using YegLens.Domain.Entities;

namespace YegLens.Infrastructure.Data;

public static class DatasetRegistry
{
    public static readonly DataSource[] Entries =
    {
        DataSource.Create("neighbourhoods", "Neighbourhoods", "65fr-66s6", "Administrative",
            "MultiPolygon", "weekly"),
        DataSource.Create("parks", "Parks", "gdd9-eqv9", "Parks and Recreation",
            "MultiPolygon", "weekly"),
        DataSource.Create("playgrounds", "Playgrounds", "9nqb-w48x", "Parks and Recreation",
            "Point", "weekly"),
        DataSource.Create("libraries", "Public Libraries", "jn25-zspi", "Community",
            "Point", "weekly"),
        DataSource.Create("transit_stops", "ETS Bus Stops", "bubb-yjc9", "Transit",
            "Point", "weekly"),
        DataSource.Create("schools", "EPSB School Locations", "996c-239n", "Education",
            "Point", "weekly"),
        DataSource.Create("building_permits", "General Building Permits", "24uj-dj8v", "Development",
            "Point", "nightly"),
        DataSource.Create("development_permits", "Development Permits", "2ccn-pwtu", "Development",
            "Point", "nightly"),
        DataSource.Create("traffic_disruptions", "Traffic Disruptions", "k4tx-5k8p", "Construction",
            "Point", "every_30_minutes"),
        DataSource.Create("311_requests", "311 Requests", "q7ua-agfg", "Services",
            null, "nightly"),
        DataSource.Create("current_assessments", "Property Assessment Data (Current)", "q7d6-ambg", "Housing",
            null, "monthly"),
        DataSource.Create("historical_assessments", "Property Assessment Data (Historical)", "qi6a-xuwt", "Housing",
            null, "annually"),
    };
}
