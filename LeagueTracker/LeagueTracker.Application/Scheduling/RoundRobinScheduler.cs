

namespace LeagueTracker.Application.Scheduling;

public record Pairing(int HomeTeamId, int AwayTeamId);
public record ScheduledRound(int Round, IReadOnlyList<Pairing> Pairings, int? ByeTeamId);

public static class RoundRobinScheduler
{
    public static IReadOnlyList<ScheduledRound> Generate(IReadOnlyList<int> teamIds, bool doubleRoundRobin)
    {
        if (teamIds.Count < 2)
        {
            throw new ArgumentException("Potrebna su bar dva tima.", nameof(teamIds));
        }

        if (teamIds.Distinct().Count() != teamIds.Count)
        {
            throw new ArgumentException("Timovi se ne smeju ponavljati.", nameof(teamIds));
        }

        var slots = teamIds.Select(id => (int?)id).ToList();
        if (slots.Count % 2 == 1)
        {
            slots.Add(null);
        }

        var slotCount = slots.Count;
        var balance = teamIds.ToDictionary(id => id, _ => 0);
        var firstLeg = new List<ScheduledRound>();

        for (var round = 1; round < slotCount; round++)
        {
            var pairings = new List<Pairing>();
            int? bye = null;

            for (var i = 0; i < slotCount / 2; i++)
            {
                var a = slots[i];
                var b = slots[slotCount - 1 - i];

                if (a is null || b is null)
                {
                    bye = a ?? b;
                    continue;
                }

                pairings.Add(Orient(a.Value, b.Value, balance));
            }

            firstLeg.Add(new ScheduledRound(round, pairings, bye));

            // Rotacija: prvi tim ostaje, poslednji prelazi na drugo mesto
            var last = slots[^1];
            slots.RemoveAt(slotCount - 1);
            slots.Insert(1, last);
        }

        if (!doubleRoundRobin)
        {
            return firstLeg;
        }

        // Revanš: isti parovi istim redom, ali domaćin i gost zamenjuju mesta
        var secondLeg = firstLeg.Select(r => new ScheduledRound(
            r.Round + firstLeg.Count,
            r.Pairings.Select(p => new Pairing(p.AwayTeamId, p.HomeTeamId)).ToList(),
            r.ByeTeamId));

        return firstLeg.Concat(secondLeg).ToList();
    }

    private static Pairing Orient(int a, int b, Dictionary<int, int> balance)
    {
        var (home, away) = balance[a] <= balance[b] ? (a, b) : (b, a);

        balance[home]++;
        balance[away]--;

        return new Pairing(home, away);
    }
}
