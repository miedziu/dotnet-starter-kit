using FSH.Modules.Civic.Domain;
using FSH.Modules.Civic.Features.v1.Candidates;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FSH.Modules.Civic.Data;

/// <summary>
/// Dev-only demo content for the civic tables: seven fictional Candidates in
/// each of the 41 electoral districts plus the agreed starter Proposals in
/// every scope (Country, each Voivodeship, powiat zielonogórski 809 and
/// gmina Sulechów 809063), with a minimal coherent layer of activity
/// (votes, sentiments, tags, referrals, approvals) so no seeded card starts
/// at zero. Invoked exclusively by the DbMigrator's <c>seed-demo</c> verb —
/// never by <see cref="CivicDbInitializer"/>, so production databases keep
/// only the reference data from <see cref="CivicSeedData"/>.
/// <para>
/// Idempotent per entity: every step loads the rows that already exist and
/// inserts only the missing ones, so re-running <c>seed-demo</c> (or running
/// it against a database that already carries the production starter
/// proposals) is a no-op for what is present. Proposal de-duplication is by
/// normalized (Title, ScopeLevel, ScopeId), matching the handler rule.
/// </para>
/// </summary>
public static class CivicDemoSeedData
{
    /// <summary>First profile id of the reserved demo block (real Identity ids stay far below it).</summary>
    public const int FirstSeedUserIntId = 1_000_001;

    /// <summary>Candidates seeded into each of the 41 electoral districts.</summary>
    public const int CandidatesPerDistrict = 7;

    private const int DistrictCount = 41;
    private const int ZielonaGoraDistrictCode = 809;
    private const int SulechowCommuneCode = 809064;
    private const int ReferralPointVoteValue = 15;

    private sealed record ProposalTemplate(string Title, string Description);

    // The first three are the production starter proposals (CivicSeedData.BuildProposals);
    // seed-demo reuses them so the country scope ends up with exactly seven.
    private static readonly ProposalTemplate[] ProposalTemplates =
    [
        new(
            "Publikowanie protokołów głosowań rad",
            "Wymagać, aby każda rada powiatu publikowała przeszukiwalne protokoły głosowań imiennych w ciągu 30 dni od każdej sesji."),
        new(
            "Otwarty budżet powiatu",
            "Publikować budżety powiatów jako zbiory danych w formacie maszynowym, aktualizowane co miesiąc i powiązane ze stroną powiatu."),
        new(
            "Miesięczne pytania i odpowiedzi obywatelskie",
            "Organizować co miesiąc publiczne spotkanie pytań i odpowiedzi z kandydatem powiatu, z pytaniami zbieranymi online."),
        new(
            "Jawne wydatki i umowy administracji publicznej",
            "Publikować w otwartym rejestrze wydatki, umowy i zamówienia publiczne wraz z wykonawcami i kosztami realizacji."),
        new(
            "Budżet obywatelski z wiążącym głosowaniem mieszkańców",
            "Wprowadzić budżet obywatelski, którego wynik głosowania mieszkańców jest wiążący dla organu stanowiącego."),
        new(
            "Planowanie przestrzenne z obowiązkowymi konsultacjami mieszkańców",
            "Każdy plan zagospodarowania przestrzennego wymaga publicznych konsultacji z co najmniej 30-dniowym terminem na uwagi mieszkańców."),
        new(
            "Otwarty rejestr obietnic wyborczych",
            "Prowadzić publiczny rejestr obietnic wyborczych kandydatów i osób pełniących funkcje publiczne, z terminami i statusem realizacji."),
    ];

    private static readonly ProposalTemplate[] PendingProposalTemplates =
    [
        new(
            "Dostępność urzędów wieczorem i w soboty",
            "Wydłużyć godziny pracy urzędów tak, aby sprawy mieszkańców dało się załatwić także po godzinach pracy i w soboty."),
        new(
            "Uproszczenie wzorów pism urzędowych",
            "Ujednolicić i uprościć urzędowe wzory pism tak, aby mieszkaniec wypełnił je bez pomocy prawnika."),
    ];

    private static readonly string[] Tags =
    [
        "transparentność", "budżet", "wybory", "konsultacje",
        "dane otwarte", "samorząd", "inwestycje", "prawa mieszkańców",
    ];

    private static readonly string[] Parties =
    [
        "Partia Przykładowa 1", "Partia Przykładowa 2", "Partia Przykładowa 3",
    ];

    // Interleaved female/male pairs; combined with the surname rotation in
    // CandidateNameFor they yield a unique fictional name for every sequence.
    private static readonly string[] FirstNames =
    [
        "Anna", "Jan", "Maria", "Piotr", "Katarzyna", "Krzysztof", "Małgorzata", "Andrzej",
        "Agnieszka", "Tomasz", "Ewa", "Paweł", "Magdalena", "Michał", "Natalia", "Marcin",
        "Joanna", "Stanisław", "Aleksandra", "Łukasz", "Monika", "Józef", "Karolina", "Adam",
        "Paulina", "Antoni", "Marta", "Franciszek", "Julia", "Jakub", "Zofia", "Mateusz",
        "Hanna", "Szymon", "Laura", "Dawid", "Weronika", "Kacper", "Dominika", "Wojciech",
        "Patrycja", "Bartłomiej", "Izabela", "Rafał", "Justyna", "Grzegorz", "Kinga", "Marek",
        "Sylwia", "Ryszard", "Beata", "Henryk", "Renata", "Zbigniew", "Halina", "Kazimierz",
    ];

    private static readonly string[] Surnames =
    [
        "Nowak", "Kowalski", "Wiśniewski", "Wójcik", "Kowalczyk", "Lewandowski", "Zając", "Król",
        "Wieczorek", "Mazur", "Krawczyk", "Piotrowski", "Grabowski", "Nowakowski", "Pawłowski", "Michalski",
        "Adamczyk", "Dąbrowski", "Jankowski", "Woźniak", "Kozłowski", "Zieliński", "Szymański", "Kaczmarek",
        "Urban", "Sikora", "Baran", "Michalak",
    ];

    private sealed record DistrictSlot(
        ElectoralDistrict District,
        int DistrictIndex,
        int Slot,
        int Sequence);

    /// <summary>
    /// Seeds the demo candidates, profiles, proposals and the minimal activity
    /// layer. Requires the reference data from <see cref="CivicSeedData"/>
    /// (41 districts, TERC territories with the powiat→okręg mapping); logs a
    /// warning and returns when it is missing.
    /// </summary>
    public static async Task SeedAsync(
        CivicDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(logger);

        List<ElectoralDistrict> districts = await dbContext.ElectoralDistricts
            .AsNoTracking()
            .OrderBy(d => d.Number)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (districts.Count != DistrictCount)
        {
            logger.LogWarning(
                "[Civic demo-seed] expected {Expected} electoral districts but found {Actual}; skipping civic demo seed.",
                DistrictCount, districts.Count);
            return;
        }

        List<Voivodeship> voivodeships = await dbContext.Voivodeships
            .AsNoTracking()
            .OrderBy(v => v.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (voivodeships.Count == 0)
        {
            logger.LogWarning("[Civic demo-seed] no TERC territory rows; skipping civic demo seed.");
            return;
        }

        int lastSeedUserIntId = FirstSeedUserIntId + (DistrictCount * CandidatesPerDistrict) - 1;

        // A commune inside a powiat mapped to each district. Communes with a
        // single SIMC locality get that city filled in automatically.
        var territories = new Dictionary<int, (int VoivodeshipCode, int DistrictCode, int CommuneCode, int? CityCode)>();
        foreach (ElectoralDistrict district in districts)
        {
            var territory = await (
                from d in dbContext.Districts.AsNoTracking()
                join c in dbContext.Communes.AsNoTracking() on d.Id equals c.DistrictCode
                where d.ElectoralDistrictId == district.Id
                orderby c.Id
                select new { VoivodeshipCode = d.VoivodeshipCode, DistrictCode = d.Id, CommuneCode = c.Id })
                .FirstOrDefaultAsync(cancellationToken)
                .ConfigureAwait(false);
            if (territory is not null)
            {
                List<int> communeCities = await dbContext.Cities
                    .AsNoTracking()
                    .Where(city => city.CommuneCode == territory.CommuneCode)
                    .OrderBy(city => city.Id)
                    .Select(city => city.Id)
                    .ToListAsync(cancellationToken)
                    .ConfigureAwait(false);
                int? cityCode = communeCities.Count == 1 ? communeCities[0] : null;
                territories[district.Number] = (
                    territory.VoivodeshipCode,
                    territory.DistrictCode,
                    territory.CommuneCode,
                    cityCode);
            }
        }

        var slots = new List<DistrictSlot>();
        for (int d = 0; d < districts.Count; d++)
        {
            if (!territories.ContainsKey(districts[d].Number))
            {
                continue;
            }

            for (int slot = 0; slot < CandidatesPerDistrict; slot++)
            {
                slots.Add(new DistrictSlot(districts[d], d, slot, (d * CandidatesPerDistrict) + slot));
            }
        }

        if (slots.Count == 0)
        {
            logger.LogWarning("[Civic demo-seed] no electoral district maps to a commune; skipping civic demo seed.");
            return;
        }

        HashSet<int> existingProfileIds = await dbContext.UserProfiles
            .AsNoTracking()
            .Where(p => p.Id >= FirstSeedUserIntId && p.Id <= lastSeedUserIntId)
            .Select(p => p.Id)
            .ToHashSetAsync(cancellationToken)
            .ConfigureAwait(false);

        var candidateIdByUserIntId = await dbContext.Candidates
            .AsNoTracking()
            .Where(c => c.UserIntId >= FirstSeedUserIntId && c.UserIntId <= lastSeedUserIntId)
            .Select(c => new { c.UserIntId, c.Id })
            .ToDictionaryAsync(c => c.UserIntId, c => c.Id, cancellationToken)
            .ConfigureAwait(false);

        // ─── Profiles ───────────────────────────────────────────────────
        var profilesToAdd = new List<CivicUserProfile>();
        foreach (DistrictSlot slot in slots)
        {
            int userIntId = FirstSeedUserIntId + slot.Sequence;
            if (existingProfileIds.Contains(userIntId))
            {
                continue;
            }

            (string firstName, string lastName) = CandidateNameFor(slot.Sequence);
            (int voivodeshipCode, int districtCode, int communeCode, int? cityCode) = territories[slot.District.Number];
            var profile = CivicUserProfile.StartRegistration(
                userIntId,
                $"seed-demo-{userIntId}",
                DateTime.UtcNow.AddYears(10));
            profile.SetTerritory(voivodeshipCode, districtCode, communeCode, cityCode, slot.District.Id);
            profile.CompleteRegistration($"demo.candidate.{slot.Sequence + 1:000}", firstName, lastName);
            profilesToAdd.Add(profile);
        }

        if (profilesToAdd.Count > 0)
        {
            dbContext.UserProfiles.AddRange(profilesToAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        // ─── Candidates ─────────────────────────────────────────────────
        var candidatesToAdd = new List<Candidate>();
        foreach (DistrictSlot slot in slots)
        {
            int userIntId = FirstSeedUserIntId + slot.Sequence;
            if (candidateIdByUserIntId.ContainsKey(userIntId))
            {
                continue;
            }

            (string firstName, string lastName) = CandidateNameFor(slot.Sequence);
            string fullName = $"{firstName} {lastName}";
            var candidate = Candidate.Register(
                fullName,
                slot.District.Id,
                CivicElections.Parliament2027.Id,
                userIntId,
                Parties[slot.Sequence % Parties.Length],
                $"Kandydat w okręgu {slot.District.Code} ({slot.District.SeatCity}). "
                    + "Profil demonstracyjny utworzony przez seed-demo.",
                photoUrl: null,
                email: null);
            candidatesToAdd.Add(candidate);
            candidateIdByUserIntId[userIntId] = candidate.Id;
        }

        // ─── Proposals ──────────────────────────────────────────────────
        var proposalIdByKey = await LoadProposalIdsAsync(dbContext, cancellationToken).ConfigureAwait(false);
        var proposalsToAdd = new List<Proposal>();
        var proposalTargets = BuildProposalTargets(voivodeships);

        foreach ((ProposalScopeLevel level, int scopeId, string scopeName, int templateIndex) in proposalTargets)
        {
            ProposalTemplate template = ProposalTemplates[templateIndex];
            string key = ProposalKey(level, scopeId, template.Title);
            if (proposalIdByKey.ContainsKey(key))
            {
                continue;
            }

            string description = level == ProposalScopeLevel.Country
                ? template.Description
                : $"{template.Description} Dotyczy: {scopeName}.";
            var proposal = Proposal.Create(
                template.Title,
                description,
                level,
                scopeId,
                ProposalType.Perpetual,
                endDateUtc: null,
                authorUserIntId: null,
                creatorReputationWeight: 0,
                isPublished: true);
            proposalsToAdd.Add(proposal);
            proposalIdByKey[key] = proposal.Id;
        }

        foreach (ProposalTemplate template in PendingProposalTemplates)
        {
            string key = ProposalKey(ProposalScopeLevel.Country, Country.PolandId, template.Title);
            if (proposalIdByKey.ContainsKey(key))
            {
                continue;
            }

            var proposal = Proposal.Create(
                template.Title,
                template.Description,
                ProposalScopeLevel.Country,
                Country.PolandId,
                ProposalType.Perpetual,
                endDateUtc: null,
                authorUserIntId: null,
                creatorReputationWeight: 0,
                isPublished: false);
            proposalsToAdd.Add(proposal);
            proposalIdByKey[key] = proposal.Id;
        }

        if (candidatesToAdd.Count > 0 || proposalsToAdd.Count > 0)
        {
            dbContext.Candidates.AddRange(candidatesToAdd);
            dbContext.Proposals.AddRange(proposalsToAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        // ─── Tags ───────────────────────────────────────────────────────
        Dictionary<string, Guid> tagIdByName = await dbContext.Tags
            .AsNoTracking()
            .Select(t => new { t.Id, t.Name })
            .ToDictionaryAsync(t => t.Name, t => t.Id, cancellationToken)
            .ConfigureAwait(false);

        var tagsToAdd = new List<Tag>();
        foreach (string tagName in Tags)
        {
            string normalized = Tag.Normalize(tagName);
            if (!tagIdByName.ContainsKey(normalized))
            {
                var tag = Tag.Create(tagName);
                tagsToAdd.Add(tag);
                tagIdByName[normalized] = tag.Id;
            }
        }

        if (tagsToAdd.Count > 0)
        {
            dbContext.Tags.AddRange(tagsToAdd);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        // ─── Minimal activity layer (one per seeded entity) ─────────────
        List<Guid> allProposalIds = proposalTargets
            .Select(t => proposalIdByKey[ProposalKey(t.Level, t.ScopeId, ProposalTemplates[t.TemplateIndex].Title)])
            .ToList();

        HashSet<int> candidateVoters = await dbContext.CandidateVotes
            .AsNoTracking()
            .Where(v => v.ElectionId == CivicElections.Parliament2027.Id
                && v.UserIntId >= FirstSeedUserIntId && v.UserIntId <= lastSeedUserIntId)
            .Select(v => v.UserIntId)
            .ToHashSetAsync(cancellationToken)
            .ConfigureAwait(false);

        HashSet<(Guid, int)> sentimentPairs = (await dbContext.CandidateSentimentVotes
            .AsNoTracking()
            .Where(v => v.UserIntId >= FirstSeedUserIntId && v.UserIntId <= lastSeedUserIntId)
            .Select(v => new { v.CandidateId, v.UserIntId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(v => (v.CandidateId, v.UserIntId))
            .ToHashSet();

        HashSet<(Guid, int)> proposalVotePairs = (await dbContext.ProposalVotes
            .AsNoTracking()
            .Where(v => v.UserIntId >= FirstSeedUserIntId && v.UserIntId <= lastSeedUserIntId)
            .Select(v => new { v.ProposalId, v.UserIntId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(v => (v.ProposalId, v.UserIntId))
            .ToHashSet();

        HashSet<(int, int)> referralPairs = (await dbContext.Referrals
            .AsNoTracking()
            .Where(r => (r.ReferrerUserIntId >= FirstSeedUserIntId && r.ReferrerUserIntId <= lastSeedUserIntId)
                || (r.NewReferredUserIntId >= FirstSeedUserIntId && r.NewReferredUserIntId <= lastSeedUserIntId))
            .Select(r => new { r.ReferrerUserIntId, r.NewReferredUserIntId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(r => (r.ReferrerUserIntId, r.NewReferredUserIntId))
            .ToHashSet();

        HashSet<int> referralPointVoters = await dbContext.ReferralPointVotes
            .AsNoTracking()
            .Where(v => v.UserIntId >= FirstSeedUserIntId && v.UserIntId <= lastSeedUserIntId)
            .Select(v => v.UserIntId)
            .ToHashSetAsync(cancellationToken)
            .ConfigureAwait(false);

        HashSet<(Guid, int)> approvalPairs = (await dbContext.ProposalApprovals
            .AsNoTracking()
            .Where(a => a.UserIntId >= FirstSeedUserIntId && a.UserIntId <= lastSeedUserIntId)
            .Select(a => new { a.ProposalId, a.UserIntId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(a => (a.ProposalId, a.UserIntId))
            .ToHashSet();

        HashSet<(Guid, Guid)> candidateTagPairs = (await dbContext.CandidateTags
            .AsNoTracking()
            .Select(t => new { t.CandidateId, t.TagId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(t => (t.CandidateId, t.TagId))
            .ToHashSet();

        HashSet<(Guid, Guid)> proposalTagPairs = (await dbContext.ProposalTags
            .AsNoTracking()
            .Select(t => new { t.ProposalId, t.TagId })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false))
            .Select(t => (t.ProposalId, t.TagId))
            .ToHashSet();

        var candidateVotesToAdd = new List<CandidateVote>();
        var sentimentsToAdd = new List<CandidateSentimentVote>();
        var candidateTagsToAdd = new List<CandidateTag>();
        var referralsToAdd = new List<CivicReferral>();
        var referralPointVotesToAdd = new List<ReferralPointVote>();

        for (int d = 0; d < slots.Count; d += CandidatesPerDistrict)
        {
            DistrictSlot[] districtSlots = slots.Skip(d).Take(CandidatesPerDistrict).ToArray();
            for (int s = 0; s < districtSlots.Length; s++)
            {
                DistrictSlot voter = districtSlots[s];
                int voterId = FirstSeedUserIntId + voter.Sequence;

                DistrictSlot voteTarget = districtSlots[(s + 1) % districtSlots.Length];
                Guid voteTargetId = candidateIdByUserIntId[FirstSeedUserIntId + voteTarget.Sequence];
                if (!candidateVoters.Contains(voterId))
                {
                    candidateVotesToAdd.Add(CandidateVote.Cast(CivicElections.Parliament2027.Id, voterId, voteTargetId));
                }

                DistrictSlot sentimentTarget = districtSlots[(s + 2) % districtSlots.Length];
                Guid sentimentTargetId = candidateIdByUserIntId[FirstSeedUserIntId + sentimentTarget.Sequence];
                if (!sentimentPairs.Contains((sentimentTargetId, voterId)))
                {
                    sentimentsToAdd.Add(CandidateSentimentVote.Cast(
                        sentimentTargetId, voterId, CandidateSentiment.Like, note: null));
                }

                Guid candidateId = candidateIdByUserIntId[voterId];
                Guid tagId = tagIdByName[Tag.Normalize(Tags[voter.Sequence % Tags.Length])];
                if (!candidateTagPairs.Contains((candidateId, tagId)))
                {
                    candidateTagsToAdd.Add(CandidateTag.Create(candidateId, tagId));
                }

                if (s > 0)
                {
                    int referrerId = FirstSeedUserIntId + districtSlots[s - 1].Sequence;
                    if (!referralPairs.Contains((referrerId, voterId)))
                    {
                        referralsToAdd.Add(CivicReferral.Create(referrerId, voterId));
                    }
                }
                else if (!referralPointVoters.Contains(voterId))
                {
                    referralPointVotesToAdd.Add(ReferralPointVote.Cast(voterId, ReferralPointVoteValue));
                }
            }
        }

        var proposalVotesToAdd = new List<ProposalVote>();
        var proposalTagsToAdd = new List<ProposalTag>();
        for (int i = 0; i < allProposalIds.Count; i++)
        {
            Guid proposalId = allProposalIds[i];
            int voterId = FirstSeedUserIntId + (i % slots.Count);
            if (!proposalVotePairs.Contains((proposalId, voterId)))
            {
                proposalVotesToAdd.Add(ProposalVote.Cast(proposalId, voterId));
            }

            Guid tagId = tagIdByName[Tag.Normalize(Tags[i % Tags.Length])];
            if (!proposalTagPairs.Contains((proposalId, tagId)))
            {
                proposalTagsToAdd.Add(ProposalTag.Create(proposalId, tagId));
            }
        }

        var approvalsToAdd = new List<ProposalApproval>();
        for (int i = 0; i < PendingProposalTemplates.Length; i++)
        {
            Guid pendingId = proposalIdByKey[ProposalKey(
                ProposalScopeLevel.Country, Country.PolandId, PendingProposalTemplates[i].Title)];
            int approverId = FirstSeedUserIntId + i;
            if (!approvalPairs.Contains((pendingId, approverId)))
            {
                approvalsToAdd.Add(ProposalApproval.Cast(pendingId, approverId, isApprove: true, weight: 1));
            }
        }

        dbContext.CandidateVotes.AddRange(candidateVotesToAdd);
        dbContext.CandidateSentimentVotes.AddRange(sentimentsToAdd);
        dbContext.CandidateTags.AddRange(candidateTagsToAdd);
        dbContext.Referrals.AddRange(referralsToAdd);
        dbContext.ReferralPointVotes.AddRange(referralPointVotesToAdd);
        dbContext.ProposalVotes.AddRange(proposalVotesToAdd);
        dbContext.ProposalTags.AddRange(proposalTagsToAdd);
        dbContext.ProposalApprovals.AddRange(approvalsToAdd);
        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation(
                "[Civic demo-seed] civic demo data present: {Candidates} candidates, {Proposals} proposals, "
                    + "{CandidateVotes} candidate votes, {ProposalVotes} proposal votes",
                candidateIdByUserIntId.Count,
                allProposalIds.Count,
                candidateVotesToAdd.Count,
                proposalVotesToAdd.Count);
        }
    }

    private static async Task<Dictionary<string, Guid>> LoadProposalIdsAsync(
        CivicDbContext dbContext,
        CancellationToken cancellationToken)
    {
        List<ProposalKeyRow> existing = await dbContext.Proposals
            .AsNoTracking()
            .Select(p => new ProposalKeyRow(p.Title, p.ScopeLevel, p.ScopeId, p.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return existing.ToDictionary(
            p => ProposalKey(p.ScopeLevel, p.ScopeId, p.Title),
            p => p.Id);
    }

    private sealed record ProposalKeyRow(string Title, ProposalScopeLevel ScopeLevel, int ScopeId, Guid Id);

    private static List<(ProposalScopeLevel Level, int ScopeId, string ScopeName, int TemplateIndex)> BuildProposalTargets(
        IReadOnlyList<Voivodeship> voivodeships)
    {
        var targets = new List<(ProposalScopeLevel, int, string, int)>();
        for (int i = 0; i < ProposalTemplates.Length; i++)
        {
            targets.Add((ProposalScopeLevel.Country, Country.PolandId, "Polska", i));
        }

        foreach (Voivodeship voivodeship in voivodeships)
        {
            for (int i = 0; i < ProposalTemplates.Length; i++)
            {
                targets.Add((ProposalScopeLevel.Voivodeship, voivodeship.Id, voivodeship.Name, i));
            }
        }

        // Powiat zielonogórski: templates 1-2 (protokoły, budżet powiatu).
        targets.Add((ProposalScopeLevel.District, ZielonaGoraDistrictCode, "powiat zielonogórski", 0));
        targets.Add((ProposalScopeLevel.District, ZielonaGoraDistrictCode, "powiat zielonogórski", 1));
        // Gmina Sulechów (city part): template 1 (protokoły).
        targets.Add((ProposalScopeLevel.Commune, SulechowCommuneCode, "Sulechów", 0));
        return targets;
    }

    private static string ProposalKey(ProposalScopeLevel level, int scopeId, string title) =>
        $"{(int)level}|{scopeId}|{NormalizeTitle(title)}";

    private static string NormalizeTitle(string title) =>
        string.Join(' ', title.Trim().ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static (string FirstName, string LastName) CandidateNameFor(int sequence)
    {
        int surnameIndex = sequence % Surnames.Length;
        int firstNameIndex = ((sequence / Surnames.Length) + surnameIndex) % FirstNames.Length;
        string firstName = FirstNames[firstNameIndex];
        string surname = Surnames[surnameIndex];

        // Even indices are the female names of each interleaved pair.
        if (firstNameIndex % 2 == 0)
        {
            if (surname.EndsWith("dzki", StringComparison.Ordinal))
            {
                surname = $"{surname[..^4]}dzka";
            }
            else if (surname.EndsWith("cki", StringComparison.Ordinal))
            {
                surname = $"{surname[..^3]}cka";
            }
            else if (surname.EndsWith("ski", StringComparison.Ordinal))
            {
                surname = $"{surname[..^3]}ska";
            }
        }

        return (firstName, surname);
    }
}
