using System.Collections.Generic;
using UnityEngine;

public static class ShipDocumentGenerator
{
    private static readonly string[] FriendlyPorts =
        { "Liverpool", "Plymouth", "Dover", "Southampton", "Portsmouth" };

    private static readonly string[] NeutralPorts =
        { "Dublin", "Cork", "Reykjavik" };

    private static readonly string[] Flags =
        { "UK", "UK", "UK", "Ireland", "Norway" };

    private static readonly string[] CivilCargos =
        { "Grain", "Coal", "Timber", "Textiles", "Food", "Fishing gear" };

    private static readonly string[] MilitaryCargos =
        { "Ammunition", "Naval supplies", "Fuel", "Artillery parts" };

    private static readonly string[] ShipNames =
        { "Sea Lark", "North Wind", "Bright Star", "Iron Gull", "Coastal Queen",
          "Highland", "Morning Tide", "Salt Breeze", "Silver Fin", "Old Mariner" };

    public static ShipDocument Generate(int shipId, ShipType type,
        float actualCourse, float actualSpeed, int currentGameYear)
    {
        var doc = new ShipDocument
        {
            ShipId = shipId,
            ShipName = Pick(ShipNames) + " #" + shipId,
            DeclaredCourseDegrees = actualCourse,
            DeclaredSpeedKnots = actualSpeed,
            IssueYear = currentGameYear
        };

        switch (type)
        {
            case ShipType.Civilian:
                doc.Flag = Pick(Flags);
                doc.PortOfOrigin = Pick(FriendlyPorts);
                doc.Destination = Pick(FriendlyPorts);
                doc.Cargo = Pick(CivilCargos);
                doc.IssueDay = Random.Range(1, 28);
                doc.IssueMonth = Random.Range(1, 12);
                doc.Flaw = DocumentFlaw.None;
                break;

            case ShipType.Military:
                // ¬нешне Ч нормальный документ, но один изъ€н
                doc.Flag = Pick(Flags);
                doc.PortOfOrigin = Pick(FriendlyPorts);
                doc.Destination = Pick(FriendlyPorts);
                doc.Cargo = Pick(CivilCargos);
                doc.IssueDay = Random.Range(1, 28);
                doc.IssueMonth = Random.Range(1, 12);

                doc.Flaw = (DocumentFlaw)Random.Range(1, 4);
                ApplyFlaw(doc);
                break;

            case ShipType.Pirate:
                // ѕираты Ч либо без документов, либо откровенно битые
                doc.Flag = "Unknown";
                doc.PortOfOrigin = "Ч";
                doc.Destination = "Ч";
                doc.Cargo = Random.value > 0.5f ? "Ч" : "Unlisted";
                doc.IssueDay = 0;
                doc.IssueMonth = 0;
                doc.Flaw = DocumentFlaw.MissingFields;
                break;
        }

        return doc;
    }

    private static void ApplyFlaw(ShipDocument doc)
    {
        switch (doc.Flaw)
        {
            case DocumentFlaw.FlagPortMismatch:
                // ‘лаг не тот, что должен быть у порта
                doc.Flag = "Ireland";
                doc.PortOfOrigin = "Liverpool"; // Liverpool Ч британский
                break;

            case DocumentFlaw.CargoMismatch:
                // ¬оенный груз на гражданском маршруте
                doc.Cargo = Pick(MilitaryCargos);
                break;

            case DocumentFlaw.ExpiredDate:
                // ƒата выдачи на 2 года назад
                doc.IssueYear -= 2;
                break;
        }
    }

    private static T Pick<T>(T[] array) => array[Random.Range(0, array.Length)];
}