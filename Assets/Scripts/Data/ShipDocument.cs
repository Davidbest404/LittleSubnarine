using System;

[Serializable]
public class ShipDocument
{
    public int ShipId;
    public string ShipName;
    public string Flag;
    public string PortOfOrigin;
    public string Destination;
    public float DeclaredCourseDegrees;
    public float DeclaredSpeedKnots;
    public string Cargo;
    public int IssueDay;
    public int IssueMonth;
    public int IssueYear;

    [NonSerialized] public DocumentFlaw Flaw;
}