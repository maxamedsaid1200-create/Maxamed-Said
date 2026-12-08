using Dsmnetwork.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Dsmnetwork.Data;

/// <summary>
/// Applies migrations, creates the Administrator role/account from configuration and, on an empty
/// database, inserts realistic sample content for every section of the site.
/// </summary>
public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<ApplicationDbContext>();

        if (!db.Database.GetMigrations().Any())
        {
            throw new InvalidOperationException(
                "No EF Core migrations were found. From the solution folder run:\n" +
                "  dotnet tool restore\n" +
                "  dotnet ef migrations add InitialCreate --project dsmnetwork --output-dir Data/Migrations\n" +
                "then start the application again (see README.md).");
        }

        await db.Database.MigrateAsync();
        await EnsureAdministratorAsync(provider, configuration, logger);

        if (configuration.GetValue("Seed:SampleContent", true) && !await db.Programs.AnyAsync() && !await db.Topics.AnyAsync())
        {
            await SeedContentAsync(db);
            logger.LogInformation("Sample content was added to the database.");
        }
    }

    private static async Task EnsureAdministratorAsync(IServiceProvider provider, IConfiguration configuration, ILogger logger)
    {
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        if (!await roleManager.RoleExistsAsync(AppRoles.Administrator))
            await roleManager.CreateAsync(new IdentityRole(AppRoles.Administrator));
        if (!await roleManager.RoleExistsAsync(AppRoles.Member))
            await roleManager.CreateAsync(new IdentityRole(AppRoles.Member));

        var userName = configuration["Admin:UserName"];
        var email = configuration["Admin:Email"];
        var password = configuration["Admin:Password"];
        if (string.IsNullOrWhiteSpace(userName)) userName = email;
        if (string.IsNullOrWhiteSpace(userName)) return;
        userName = userName.Trim();

        var admin = await userManager.FindByNameAsync(userName);

        // Earlier versions signed in with the email address as the user name. Convert that account once
        // to the configured username (and configured password) so existing databases keep working.
        if (admin is null && !string.IsNullOrWhiteSpace(email) && !string.Equals(email, userName, StringComparison.OrdinalIgnoreCase))
        {
            admin = await userManager.FindByEmailAsync(email);
            if (admin is not null)
            {
                await userManager.SetUserNameAsync(admin, userName);
                if (!string.IsNullOrWhiteSpace(password))
                {
                    await userManager.RemovePasswordAsync(admin);
                    var reset = await userManager.AddPasswordAsync(admin, password);
                    if (!reset.Succeeded)
                        logger.LogError("Could not set the administrator password: {Errors}", string.Join("; ", reset.Errors.Select(x => x.Description)));
                }
                logger.LogInformation("Administrator {Email} now signs in with the username {UserName}.", email, userName);
            }
        }

        if (admin is null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                if (!(await userManager.GetUsersInRoleAsync(AppRoles.Administrator)).Any())
                {
                    logger.LogWarning(
                        "No administrator exists. Set Admin:UserName and Admin:Password (user secrets or environment variables) and restart to create one.");
                }
                return;
            }

            admin = new ApplicationUser
            {
                UserName = userName,
                Email = string.IsNullOrWhiteSpace(email) ? null : email,
                EmailConfirmed = true,
                DisplayName = "DSMNETWORK Administrator"
            };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                logger.LogError("Could not create the administrator account: {Errors}", string.Join("; ", result.Errors.Select(x => x.Description)));
                return;
            }
            logger.LogInformation("Administrator account {UserName} was created.", userName);
        }

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Administrator))
            await userManager.AddToRoleAsync(admin, AppRoles.Administrator);
    }

    private static async Task SeedContentAsync(ApplicationDbContext db)
    {
        var today = DateTime.UtcNow.Date;
        DateTime Ago(int days, int hour = 9) => today.AddDays(-days).AddHours(hour);
        DateTime Ahead(int days, int hour) => today.AddDays(days).AddHours(hour);

        // ---------------------------------------------------------------- Authors
        var amina = new Author
        {
            Name = "Amina Yusuf", JobTitle = "Managing Editor", Email = "amina.yusuf@example.org",
            Bio = "Amina leads DSMNETWORK's editorial desk, commissioning reporting and analysis on governance, cities and public life across East Africa and beyond."
        };
        var daniel = new Author
        {
            Name = "Daniel Okafor", JobTitle = "Senior Producer", Email = "daniel.okafor@example.org",
            Bio = "Daniel produces DSMNETWORK's video programs, from long-form interviews to field documentaries filmed with local crews."
        };
        var leila = new Author
        {
            Name = "Leila Hassan", JobTitle = "Research Lead", Email = "leila.hassan@example.org",
            Bio = "Leila heads the DSMNETWORK research team, turning field research and public data into reports that are rigorous and readable."
        };
        var samuel = new Author
        {
            Name = "Samuel Mwangi", JobTitle = "Community & Events Editor", Email = "samuel.mwangi@example.org",
            Bio = "Samuel curates DSMNETWORK's forums, workshops and screenings, bringing readers and contributors into the same room."
        };

        // ---------------------------------------------------------------- Categories
        var interviews = new Category { Name = "Interviews", Slug = "interviews", Scope = CategoryScope.Programs, Description = "Long-form conversations with people shaping institutions, businesses and communities." };
        var documentary = new Category { Name = "Documentary", Slug = "documentary", Scope = CategoryScope.Programs, Description = "Short films and series reported from the ground." };
        var explainers = new Category { Name = "Explainers", Slug = "explainers", Scope = CategoryScope.Programs, Description = "Clear, visual explanations of complex subjects." };
        var analysis = new Category { Name = "Analysis", Slug = "analysis", Scope = CategoryScope.Topics, Description = "Context and interpretation of the forces shaping the news." };
        var research = new Category { Name = "Research", Slug = "research", Scope = CategoryScope.Topics, Description = "Evidence-led studies from the DSMNETWORK research team and partners." };
        var reports = new Category { Name = "Reports", Slug = "reports", Scope = CategoryScope.Topics, Description = "In-depth reporting on people, places and systems." };
        var features = new Category { Name = "Features", Slug = "features", Scope = CategoryScope.Topics, Description = "Profiles, essays and stories told at length." };
        var opinion = new Category { Name = "Opinion", Slug = "opinion", Scope = CategoryScope.Topics, Description = "Arguments and perspectives from contributors." };
        var forums = new Category { Name = "Forums", Slug = "forums", Scope = CategoryScope.Events, Description = "Public conversations and panel discussions." };
        var workshops = new Category { Name = "Workshops", Slug = "workshops", Scope = CategoryScope.Events, Description = "Hands-on training sessions for practitioners." };
        var screenings = new Category { Name = "Screenings", Slug = "screenings", Scope = CategoryScope.Events, Description = "Film screenings followed by conversations with the makers." };

        // ---------------------------------------------------------------- Tags
        Tag NewTag(string name) => new() { Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-') };
        var climate = NewTag("Climate");
        var technology = NewTag("Technology");
        var economy = NewTag("Economy");
        var governance = NewTag("Governance");
        var culture = NewTag("Culture");
        var education = NewTag("Education");
        var cities = NewTag("Cities");
        var youth = NewTag("Youth");
        var media = NewTag("Media");
        var water = NewTag("Water");
        var trade = NewTag("Trade");
        var health = NewTag("Health");

        // ---------------------------------------------------------------- Regions
        var global = new Region
        {
            Name = "Global", Slug = "global", Type = RegionType.Global, Status = ContentStatus.Published, ImageUrl = "/images/region-global.svg",
            Summary = "Shared challenges that cross every border: climate, technology, trade and the future of work.",
            Description = "Some stories cannot be told from one place. Our Global coverage follows the forces that connect communities everywhere — climate and energy, technology and media, migration, trade and public health — and asks what they mean for people on the ground."
        };
        var africa = new Region
        {
            Name = "Africa", Slug = "africa", Type = RegionType.Continent, Status = ContentStatus.Published, ImageUrl = "/images/region-africa.svg",
            Summary = "The world's youngest continent, told through its builders, thinkers and institutions.",
            Description = "From fast-growing cities to farming communities adapting to a changing climate, our Africa coverage centres the people building what comes next. We pay particular attention to policy, enterprise, culture and the ideas travelling between African regions.",
            Countries = "54 countries"
        };
        var eastAfrica = new Region
        {
            Name = "East Africa", Slug = "east-africa", Type = RegionType.RegionalGroup, ParentRegion = africa, Status = ContentStatus.Published, ImageUrl = "/images/region-east-africa.svg",
            Summary = "A dynamic, connected region of innovators, traders and storytellers.",
            Description = "East Africa is home to some of the continent's most dynamic technology hubs, busiest ports and most creative cultural scenes. We report on regional integration, entrepreneurship, cities and the institutions that hold them together.",
            Countries = "Kenya, Uganda, Tanzania, Rwanda, Burundi, South Sudan"
        };
        var horn = new Region
        {
            Name = "Horn of Africa", Slug = "horn-of-africa", Type = RegionType.RegionalGroup, ParentRegion = africa, Status = ContentStatus.Published, ImageUrl = "/images/region-horn-of-africa.svg",
            Summary = "Resilient communities at a strategic crossroads between Africa and the Gulf.",
            Description = "The Horn of Africa sits at one of the world's most important crossroads. Our coverage follows climate adaptation, trade corridors, diaspora connections, digital finance and the everyday resilience of its communities.",
            Countries = "Somalia, Ethiopia, Djibouti, Eritrea"
        };
        var somalia = new Region
        {
            Name = "Somalia", Slug = "somalia", Type = RegionType.Country, ParentRegion = horn, Status = ContentStatus.Published, ImageUrl = "/images/region-somalia.svg",
            Summary = "Enterprise, culture and rebuilding along Africa's longest mainland coastline.",
            Description = "Somalia's story is one of enterprise and renewal: a vibrant private sector, a global diaspora, a rich literary tradition and young people shaping new institutions. We report from Mogadishu, Hargeisa, Garowe, Kismayo and beyond."
        };
        var kenya = new Region
        {
            Name = "Kenya", Slug = "kenya", Type = RegionType.Country, ParentRegion = eastAfrica, Status = ContentStatus.Published, ImageUrl = "/images/region-kenya.svg",
            Summary = "A regional hub for technology, media and civic life.",
            Description = "Kenya is a regional centre for technology, finance, media and civil society. Our coverage looks beyond Nairobi to secondary cities, counties and the young founders, artists and organisers redefining the country."
        };
        var middleEast = new Region
        {
            Name = "Middle East", Slug = "middle-east", Type = RegionType.RegionalGroup, Status = ContentStatus.Published, ImageUrl = "/images/region-middle-east.svg",
            Summary = "Trade, energy and the deep ties linking the Gulf with East Africa.",
            Description = "The Middle East and East Africa have been linked by trade, faith, language and family for centuries. We follow the investment, shipping, labour migration and cultural exchange that continue to bind both shores of the Red Sea.",
            Countries = "Saudi Arabia, United Arab Emirates, Qatar, Oman, Yemen, Jordan"
        };
        var europe = new Region
        {
            Name = "Europe", Slug = "europe", Type = RegionType.Continent, Status = ContentStatus.Published, ImageUrl = "/images/region-europe.svg",
            Summary = "Policy, diaspora and partnerships seen from both sides of the Mediterranean.",
            Description = "Europe's decisions on climate, migration, aid and trade reach far beyond its borders. Our Europe coverage examines those choices and the diaspora communities who connect European cities with home."
        };

        // ---------------------------------------------------------------- Programs & episodes
        var nextChapter = new MediaProgram
        {
            Title = "The Next Chapter", Slug = "the-next-chapter", Category = interviews, Author = daniel, IsFeatured = true,
            Status = ContentStatus.Published, PublishedAt = Ago(60), ImageUrl = "/images/program-next-chapter.svg",
            ShortDescription = "Long-form conversations with the people shaping the next generation of ideas, institutions and communities.",
            FullDescription = "The Next Chapter is DSMNETWORK's flagship interview series. Each episode sits down with one guest — a founder, a public servant, an artist, a scientist — for an unhurried conversation about the decisions that shaped their work and the future they are trying to build.\n\nThe series is filmed in the cities our guests call home and is released every two weeks.",
            SeoDescription = "Long-form interviews with founders, public servants, artists and scientists shaping what comes next."
        };
        nextChapter.Episodes.Add(Episode(1, "Building with purpose", "A conversation about people-first innovation, and why the best products start with listening.", "42 min", Ago(58), "https://www.youtube.com/watch?v=aqz-KE-bpKQ"));
        nextChapter.Episodes.Add(Episode(2, "The city as a classroom", "An urban planner on designing cities that teach, include and adapt.", "38 min", Ago(44), "https://www.youtube.com/watch?v=eRsGyueVLvQ"));
        nextChapter.Episodes.Add(Episode(3, "Trust, slowly earned", "What a decade in public service teaches about earning — and keeping — public trust.", "45 min", Ago(30), "https://www.youtube.com/watch?v=R6MlUcmOul8"));
        nextChapter.Episodes.Add(Episode(4, "Writing home", "A novelist on language, memory and telling diaspora stories for readers at home.", "36 min", Ago(16), "https://www.youtube.com/watch?v=WhWc3b3KhnY"));
        nextChapter.ProgramRegions.Add(new ProgramRegion { Region = global });
        nextChapter.ProgramRegions.Add(new ProgramRegion { Region = eastAfrica });

        var fieldNotes = new MediaProgram
        {
            Title = "Field Notes", Slug = "field-notes", Category = documentary, Author = daniel, IsFeatured = true,
            Status = ContentStatus.Published, PublishedAt = Ago(40), ImageUrl = "/images/program-field-notes.svg",
            ShortDescription = "Short documentaries from the ground: farmers, engineers, teachers and the solutions they are testing.",
            FullDescription = "Field Notes travels with local crews to meet the people quietly solving hard problems — a cooperative rebuilding soil after drought, engineers maintaining solar mini-grids, teachers running classes over the radio.\n\nEvery film is under fifteen minutes and is produced with the communities it portrays."
        };
        fieldNotes.Episodes.Add(Episode(1, "After the rains failed", "Farmers in a pastoral community share how they are adapting to longer, harsher dry seasons.", "14 min", Ago(38), "https://www.youtube.com/watch?v=aqz-KE-bpKQ"));
        fieldNotes.Episodes.Add(Episode(2, "Power on the edge of the grid", "The technicians keeping rural solar mini-grids running.", "12 min", Ago(24), "https://www.youtube.com/watch?v=eRsGyueVLvQ"));
        fieldNotes.Episodes.Add(Episode(3, "The radio school", "How a teacher kept hundreds of students learning when classrooms closed.", "13 min", Ago(9), "https://vimeo.com/76979871"));
        fieldNotes.ProgramRegions.Add(new ProgramRegion { Region = horn });
        fieldNotes.ProgramRegions.Add(new ProgramRegion { Region = somalia });
        fieldNotes.ProgramRegions.Add(new ProgramRegion { Region = kenya });

        var signal = new MediaProgram
        {
            Title = "Signal", Slug = "signal", Category = explainers, Author = amina,
            Status = ContentStatus.Published, PublishedAt = Ago(26), ImageUrl = "/images/program-signal.svg",
            ShortDescription = "A weekly explainer on technology, digital money and the platforms changing how we live and work.",
            FullDescription = "Signal breaks down one technology story each week in under ten minutes: what happened, why it matters and what to watch next. Topics range from mobile money and data protection to artificial intelligence and the economics of online platforms."
        };
        signal.Episodes.Add(Episode(1, "How mobile money actually works", "From agent networks to settlement: the plumbing behind a mobile transfer.", "9 min", Ago(25), "https://www.youtube.com/watch?v=R6MlUcmOul8"));
        signal.Episodes.Add(Episode(2, "Who owns your data?", "Data protection laws explained, and what they change for ordinary users.", "8 min", Ago(18), "https://www.youtube.com/watch?v=WhWc3b3KhnY"));
        signal.Episodes.Add(Episode(3, "AI in the newsroom", "What artificial intelligence can and cannot do for journalism.", "10 min", Ago(4), "https://www.youtube.com/watch?v=aqz-KE-bpKQ"));
        signal.ProgramRegions.Add(new ProgramRegion { Region = global });

        var commonGround = new MediaProgram
        {
            Title = "Common Ground", Slug = "common-ground", Category = interviews, Author = amina,
            Status = ContentStatus.Published, PublishedAt = Ago(12), ImageUrl = "/images/program-common-ground.svg",
            ShortDescription = "Two guests, one question, and a moderated conversation that looks for agreement rather than applause.",
            FullDescription = "Common Ground brings together guests who disagree — about policy, economics or culture — and asks them to find the places where they meet. It is a program about listening as much as arguing."
        };
        commonGround.Episodes.Add(Episode(1, "Aid or investment?", "Two economists debate what really drives long-term development.", "48 min", Ago(11), "https://www.youtube.com/watch?v=eRsGyueVLvQ"));
        commonGround.Episodes.Add(Episode(2, "Who should regulate the internet?", "A policymaker and a digital-rights advocate on platform regulation.", "51 min", Ago(3), "https://www.youtube.com/watch?v=R6MlUcmOul8"));
        commonGround.ProgramRegions.Add(new ProgramRegion { Region = middleEast });
        commonGround.ProgramRegions.Add(new ProgramRegion { Region = europe });

        // Draft program: visible in the admin and in preview, never on the public site.
        var nightShift = new MediaProgram
        {
            Title = "Night Shift", Slug = "night-shift", Category = documentary, Author = daniel,
            Status = ContentStatus.Draft, PublishedAt = Ahead(20, 9), ImageUrl = "/images/program-night-shift.svg",
            ShortDescription = "A forthcoming series about the people who keep cities running after dark.",
            FullDescription = "In development: Night Shift follows nurses, bus drivers, bakers and security guards through one night in five different cities."
        };
        nightShift.Episodes.Add(new ProgramEpisode { EpisodeNumber = 1, Title = "Pilot", Description = "Pilot episode in production.", Duration = "20 min", Status = ContentStatus.Draft, PublishedAt = Ahead(20, 9) });

        // ---------------------------------------------------------------- Topics
        var topics = new List<Topic>
        {
            NewTopic("Why local knowledge makes better policy", "local-knowledge", analysis, amina, 6, true, "/images/topic-local-knowledge.svg",
                "Institutions make stronger, more durable decisions when they treat community experience as expertise rather than an afterthought.",
                """
                Local knowledge is not a supplement to good decisions; it is their starting point. Across sectors, the most durable public programs began by treating community experience as a form of expertise.

                ## Listening before designing
                Too many projects are designed far from the places they serve and then "consulted" on once the important choices have been made. The alternative is slower at the start and faster everywhere else: spend the first weeks listening, test assumptions in public, and let early feedback change the plan.

                - Start with the questions communities are already asking.
                - Share draft plans in plain language, in local languages.
                - Measure outcomes with the people affected, not only for them.

                ## What changes in practice
                When residents help define a problem, solutions tend to be cheaper to maintain and harder to abandon. A water point placed where people actually walk gets used; a clinic that opens when farmers return from the fields gets visited.

                > Expertise and experience are not rivals. The best policy work needs both in the same room.

                None of this is new. What is new is the range of tools — community radio, messaging groups, simple open data — that make continuous listening affordable for institutions of every size.
                """,
                [governance, cities], [eastAfrica, global]),

            NewTopic("The quiet rise of mobile money in the Horn of Africa", "mobile-money-horn-of-africa", reports, leila, 9, true, "/images/topic-mobile-money.svg",
                "Mobile wallets have become everyday infrastructure across the Horn of Africa. Here is how they work, who they serve and what could come next.",
                """
                In many towns across the Horn of Africa, paying for a cup of tea, a bus fare or a month's rent by phone has become entirely ordinary. Mobile money did not arrive with a single launch; it spread shop by shop, family by family.

                ## Built on trust networks
                Long before mobile wallets, money moved through trusted networks of traders and remittance companies connecting families at home with relatives abroad. Mobile platforms built on that culture of trust, and on the agents who already knew their customers by name.

                ## Who benefits — and who is left out
                For small traders, digital payments mean less cash to carry and a record of sales that can support a loan application. For households, remittances arrive faster. But older people, people with low literacy and those without reliable network coverage can still be left behind.

                ## What to watch
                1. Interoperability between providers, so money can move freely between wallets.
                2. Consumer protection and clear dispute processes.
                3. Savings and credit products designed for irregular incomes.

                The next chapter of mobile money will be less about adoption and more about trust, fairness and resilience when networks fail.
                """,
                [economy, technology], [horn, somalia]),

            NewTopic("Water, drought and the next decade of adaptation", "water-drought-adaptation", research, leila, 15, true, "/images/topic-water.svg",
                "A research briefing on how pastoral and farming communities are adapting to more frequent droughts, and what support makes the biggest difference.",
                """
                Droughts are not new to the Horn and East Africa, but their rhythm is changing. Shorter gaps between dry seasons leave less time for herds, soils and household savings to recover.

                ## What communities are already doing
                Our research team spoke with farmers, herders and local officials across several districts. Three adaptations came up again and again:

                - Diversifying income beyond a single crop or herd.
                - Investing in water harvesting, from shallow wells to rooftop tanks.
                - Using early-warning messages to sell livestock before prices collapse.

                ## Where support matters most
                Communities consistently said that **predictable** support was worth more than large but irregular aid. Small, reliable transfers before a crisis peaks allow families to protect their assets instead of selling them.

                ## Recommendations
                Adaptation finance should reach local institutions directly, early-warning systems should be designed with the people who use them, and water infrastructure should be maintained, not only built.
                """,
                [climate, water], [horn, eastAfrica]),

            NewTopic("What young founders need from their cities", "young-founders-cities", features, amina, 20, false, "/images/topic-founders.svg",
                "Fast internet and co-working spaces help, but young entrepreneurs say what they really need is affordable housing, reliable transport and patient capital.",
                """
                Ask young founders what would help their businesses grow and the answers are rarely about technology. They talk about rent, power cuts, commutes and the cost of a first hire.

                ## Beyond the startup hub
                Innovation hubs have made a real difference, giving founders a place to meet mentors and investors. But a hub cannot fix a two-hour commute or an unreliable electricity supply.

                ## Patient capital
                Many founders described a gap between tiny grants and large venture rounds. Small, flexible loans and revenue-based financing would let more businesses grow at a sustainable pace.

                > "We don't need to become the next unicorn. We need to make payroll every month." — a founder in Nairobi

                Cities that want to keep their young talent will need to treat housing, transport and energy as part of their innovation strategy.
                """,
                [youth, cities, economy], [kenya, eastAfrica]),

            NewTopic("Rebuilding trust in public media", "rebuilding-trust-public-media", opinion, amina, 27, false, "/images/topic-public-media.svg",
                "Public-interest media will only win back audiences by being transparent about how it works and humble about what it gets wrong.",
                """
                Trust in news has been falling in many countries for years. The causes are familiar — polarisation, misinformation, business models that reward outrage — but the response cannot only be to complain about audiences.

                ## Show the work
                Newsrooms should explain how stories are chosen, sourced and corrected. Publishing corrections prominently is not a sign of weakness; it is evidence of a process that works.

                ## Serve, don't lecture
                Public media earns trust when it is useful: explaining a new tax, a school timetable or a health service in plain language. Service journalism is not glamorous, but it is how institutions become part of daily life.

                The good news is that audiences still reward honesty. The work is to keep earning it, one story at a time.
                """,
                [media, governance], [global]),

            NewTopic("Classrooms after the pandemic: lessons from five countries", "classrooms-after-the-pandemic", research, leila, 34, false, "/images/topic-classrooms.svg",
                "Schools that kept students learning through closures shared three things: simple technology, strong teacher networks and constant contact with families.",
                """
                School closures affected millions of students. Some systems recovered quickly; others are still closing the gap. What made the difference?

                ## Simple tools, used well
                Radio lessons, printed packs and messaging groups often reached more students than sophisticated online platforms. The best results came where tools matched what families already had.

                ## Teachers supporting teachers
                Where teachers had networks to share lesson plans and solve problems together, learning losses were smaller.

                ## Families as partners
                Regular contact with parents — even a weekly text message — helped students stay engaged.

                These lessons remain relevant well beyond emergencies. They describe how to build education systems that are resilient to any disruption.
                """,
                [education, youth], [africa, global]),

            NewTopic("Ports, corridors and the new geography of trade", "ports-corridors-trade", analysis, leila, 41, false, "/images/topic-trade-corridors.svg",
                "Investment in ports and road corridors is redrawing trade routes between the Horn of Africa and the Gulf. Who gains, and what are the risks?",
                """
                Along the Red Sea and the Gulf of Aden, new port terminals, free zones and road corridors are changing how goods move between Africa, the Gulf and Asia.

                ## Competition between ports
                Several ports now compete to serve the same inland markets. For landlocked economies, more options can mean lower costs and less dependence on a single route.

                ## Beyond the quay
                A port is only as useful as the roads, customs procedures and border crossings behind it. Corridor investments succeed when they reduce waiting times for ordinary traders, not only for large shippers.

                ## The risks
                Large infrastructure deals can carry significant debt and long concessions. Transparency about terms, and local participation in the jobs and services they create, will decide whether these corridors build broad prosperity.
                """,
                [trade, economy], [horn, middleEast]),

            NewTopic("The climate costs Europe doesn't count", "climate-costs-europe", analysis, amina, 48, false, "/images/topic-climate-europe.svg",
                "European climate policy is ambitious at home. Its effects on trade partners and climate-vulnerable countries deserve the same attention.",
                """
                Europe has set some of the world's most ambitious climate targets. That leadership matters. But policies designed for European markets also shape opportunities and costs in partner countries.

                ## Border measures and partners
                Carbon border measures aim to prevent emissions from simply moving elsewhere. Exporters in lower-income countries will need support to measure and reduce emissions if they are to keep access to European markets.

                ## Adaptation finance
                Communities facing droughts and floods need adaptation finance that is predictable and easy to access. Pledges are only meaningful when money reaches local institutions.

                A climate policy that counts its effects beyond Europe's borders will be fairer — and more likely to succeed.
                """,
                [climate, trade], [europe, global]),

            NewTopic("Somali literature's global moment", "somali-literature-global-moment", features, amina, 3, true, "/images/topic-literature.svg",
                "From oral poetry to prize-winning novels, Somali writers are finding new readers around the world while staying rooted in a rich tradition.",
                """
                Somali culture has long been described as a nation of poets. Oral poetry carried news, argued politics and recorded history long before it was written down.

                ## A tradition that travels
                Today, writers in Mogadishu, Hargeisa, Nairobi, Minneapolis and London are carrying that tradition into novels, essays and spoken-word performances. Many write in more than one language, moving between Somali, English and Arabic.

                ## New platforms, new readers
                Independent publishers, literary festivals and social media have created space for new voices — especially young women writers — to reach audiences at home and in the diaspora.

                ## Preserving the archive
                Libraries and community projects are digitising recordings of classic poetry so that new generations can hear them in their original form.

                The result is a literature that is confident, plural and increasingly read far beyond the Horn of Africa.
                """,
                [culture, media], [somalia, horn]),

            NewTopic("Community health workers are the backbone of primary care", "community-health-workers", reports, leila, 55, false, "/images/topic-health.svg",
                "In many rural districts, community health workers are the first and only point of contact with the health system. Supporting them pays off.",
                """
                Community health workers visit homes, track pregnancies, treat common illnesses and refer serious cases. In many rural districts they are the health system.

                ## Fair pay and supplies
                The programs that work best pay health workers fairly and keep them supplied with basic medicines and tests.

                ## Data that flows both ways
                Simple mobile tools help workers record visits, but data should also flow back to them, so they can see trends in their own communities.

                Investing in community health is one of the most cost-effective ways to strengthen primary care.
                """,
                [health], [eastAfrica, africa]),

            // Draft and archived examples: hidden from the public site.
            NewTopic("Election season explainer (draft)", "election-season-explainer", analysis, amina, -5, false, "/images/topic-election.svg",
                "A draft explainer being prepared ahead of the coming election season.",
                "This article is still being written and is only visible to administrators.",
                [governance], [eastAfrica], ContentStatus.Draft),

            NewTopic("Our year in review", "year-in-review", features, amina, 320, false, "/images/topic-year-review.svg",
                "An archived look back at last year's stories.",
                "This article has been archived and no longer appears on the public site.",
                [media], [global], ContentStatus.Archived)
        };

        // ---------------------------------------------------------------- Events
        var events = new List<Event>
        {
            NewEvent("DSMNETWORK Ideas Forum", "dsmnetwork-ideas-forum", forums, "Forum", Ahead(30, 15), Ahead(30, 19), "Nairobi, Kenya", true, "/images/event-forum.svg",
                "An afternoon of conversations about the people and ideas moving our communities forward.",
                "The DSMNETWORK Ideas Forum brings together editors, founders, public servants and community leaders for candid conversations about what is working — and what is not.\n\nThe programme includes three panel discussions, a live recording of The Next Chapter and an open reception. Entry is free, but places are limited.",
                [eastAfrica, kenya]),
            NewEvent("Data Journalism Workshop", "data-journalism-workshop", workshops, "Workshop", Ahead(12, 9), Ahead(12, 12), "Online", false, "/images/event-workshop.svg",
                "A practical, three-hour online workshop on finding, cleaning and visualising public data for stories.",
                "Led by the DSMNETWORK research team, this hands-on workshop covers finding reliable public datasets, cleaning messy spreadsheets and turning numbers into clear charts. Participants should bring a laptop with a spreadsheet application installed.",
                [global]),
            NewEvent("Field Notes: Live Screening & Q&A", "field-notes-screening", screenings, "Screening", Ahead(45, 16), Ahead(45, 18), "Mogadishu, Somalia", true, "/images/event-screening.svg",
                "A screening of the Field Notes series followed by a conversation with the filmmakers and the communities featured.",
                "Join us for an evening screening of three Field Notes films, followed by a Q&A with the production team and several of the people featured in the series.",
                [somalia, horn]),
            NewEvent("Climate Adaptation Roundtable", "climate-adaptation-roundtable", forums, "Roundtable", Ahead(60, 7), Ahead(60, 12), "Addis Ababa, Ethiopia", false, "/images/event-roundtable.svg",
                "Researchers, officials and community representatives discuss what effective drought adaptation looks like.",
                "Building on our research briefing on water and drought, this roundtable convenes researchers, local officials and community representatives to discuss financing, early warning and the maintenance of water infrastructure.",
                [horn, africa]),
            NewEvent("Future of Public Media Summit", "future-of-public-media-summit", forums, "Conference", Ago(40, 9), Ago(40, 17), "London, United Kingdom", false, "/images/event-summit.svg",
                "A one-day summit on trust, sustainability and innovation in public-interest media.",
                "Editors and media leaders from four continents met to discuss how public-interest media can rebuild trust and find sustainable funding.",
                [europe, global]),
            NewEvent("Young Founders Meetup", "young-founders-meetup", workshops, "Meetup", Ago(18, 14), Ago(18, 17), "Kigali, Rwanda", false, "/images/event-meetup.svg",
                "An informal meetup for early-stage founders to share lessons and meet mentors.",
                "Over thirty early-stage founders joined mentors and investors for an afternoon of short talks and small-group conversations.",
                [eastAfrica])
        };

        db.AddRange(amina, daniel, leila, samuel);
        db.AddRange(interviews, documentary, explainers, analysis, research, reports, features, opinion, forums, workshops, screenings);
        db.AddRange(climate, technology, economy, governance, culture, education, cities, youth, media, water, trade, health);
        db.AddRange(global, africa, eastAfrica, horn, somalia, kenya, middleEast, europe);
        db.AddRange(nextChapter, fieldNotes, signal, commonGround, nightShift);
        db.AddRange(topics);
        db.AddRange(events);
        db.ContactMessages.Add(new ContactMessage
        {
            Name = "Hodan Ali", Email = "hodan.ali@example.org", Subject = "Codsi iskaashi",
            Message = "Salaan kooxda DSMNETWORK, waxaan maamulnaa idaacad raadiyo bulsho oo waxaan jeclaan lahayn inaan dib u baahinno taxanaha Xusuus-qorka Goobta. Yaa ugu habboon inaan la xiriiro?",
            CreatedAt = Ago(1, 10), UpdatedAt = Ago(1, 10)
        });

        await db.SaveChangesAsync();

        // ---------------------------------------------------------------- local helpers
        ProgramEpisode Episode(int number, string title, string description, string duration, DateTime publishedAt, string videoUrl) => new()
        {
            EpisodeNumber = number, Title = title, Description = description, Duration = duration,
            PublishedAt = publishedAt, VideoUrl = videoUrl, Status = ContentStatus.Published,
            CreatedAt = publishedAt, UpdatedAt = publishedAt
        };

        Topic NewTopic(string title, string slug, Category category, Author author, int daysAgo, bool featured, string image,
            string summary, string content, Tag[] tags, Region[] regions, ContentStatus status = ContentStatus.Published)
        {
            var topic = new Topic
            {
                Title = title, Slug = slug, Category = category, Author = author, IsFeatured = featured, ImageUrl = image,
                ShortDescription = summary, Content = content.Trim(), Status = status,
                PublishedAt = Ago(daysAgo), CreatedAt = Ago(Math.Max(daysAgo, 0)), UpdatedAt = Ago(Math.Max(daysAgo, 0))
            };
            foreach (var tag in tags) topic.TopicTags.Add(new TopicTag { Tag = tag });
            foreach (var region in regions) topic.TopicRegions.Add(new TopicRegion { Region = region });
            return topic;
        }

        Event NewEvent(string title, string slug, Category category, string type, DateTime start, DateTime end, string location,
            bool featured, string image, string summary, string description, Region[] regions)
        {
            var item = new Event
            {
                Title = title, Slug = slug, Category = category, EventType = type, StartAt = start, EndAt = end,
                Location = location, Organizer = "DSMNETWORK", IsFeatured = featured, ImageUrl = image,
                ShortDescription = summary, FullDescription = description, Status = ContentStatus.Published
            };
            foreach (var region in regions) item.EventRegions.Add(new EventRegion { Region = region });
            return item;
        }
    }
}
