using Microsoft.EntityFrameworkCore;
using TeamCore.Models;

namespace TeamCore.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(TeamCoreDbContext db)
    {
        await db.Database.EnsureCreatedAsync();

        if (await db.Users.AnyAsync())
        {
            return; // Già popolato
        }

        // 1. Dati Società Polisportiva Esempio
        var club = new Club
        {
            Name = "Polisportiva Esempio S.S.D.",
            Address = "Palazzetto dello Sport, Viale dello Sport",
            City = "00000 Città di esempio",
            Email = "segreteria@example.com",
            Phone = "06 0000000",
            Website = "https://www.example.com",
            VatNumber = "00000000000",
            Iban = "IT00 X000 0000 0000 0000 0000 000",
            SiblingDiscountPct = 10,
            DefaultInstallments = 2,
            ReminderDaysBefore = 7
        };
        db.Clubs.Add(club);

        // 2. Stagione Sportiva
        var season2627 = new Season
        {
            Name = "2026/2027",
            StartDate = new DateTime(2026, 9, 1),
            EndDate = new DateTime(2027, 6, 30),
            Active = true
        };
        db.Seasons.Add(season2627);
        await db.SaveChangesAsync();

        // 3. Utenti di Esempio: password comune dalla variabile d'ambiente TEAMCORE_SEED_PASSWORD,
        //    altrimenti generata a caso e mostrata una sola volta nella console al primo avvio
        var seedPassword = Environment.GetEnvironmentVariable("TEAMCORE_SEED_PASSWORD");
        if (string.IsNullOrWhiteSpace(seedPassword))
        {
            seedPassword = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(12));
            Console.WriteLine($"[TeamCore] Utenti di esempio creati con password: {seedPassword} (imposta TEAMCORE_SEED_PASSWORD per sceglierla)");
        }
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(seedPassword);

        var admin = new User
        {
            FirstName = "Marco",
            LastName = "Rossi",
            Email = "admin@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Admin,
            Phone = "335 1234567"
        };
        var director = new User
        {
            FirstName = "Luca",
            LastName = "Bianchini",
            Email = "dir.sportivo@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Director,
            Phone = "338 9876543"
        };
        var treasurer = new User
        {
            FirstName = "Francesca",
            LastName = "Verdi",
            Email = "tesoreria@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Treasurer,
            Phone = "333 4455667"
        };
        var coachNeri = new User
        {
            FirstName = "Andrea",
            LastName = "Neri",
            Email = "coach.neri@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Coach,
            Phone = "333 1111111"
        };
        var coachGalli = new User
        {
            FirstName = "Stefano",
            LastName = "Galli",
            Email = "coach.galli@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Coach,
            Phone = "333 2222222"
        };
        var coachMarini = new User
        {
            FirstName = "Elena",
            LastName = "Marini",
            Email = "coach.marini@example.com",
            PasswordHash = passwordHash,
            Role = UserRole.Coach,
            Phone = "333 3333333"
        };
        var gialli = new User
        {
            FirstName = "Roberto",
            LastName = "Gialli",
            Email = "genitore.gialli@email.com",
            PasswordHash = passwordHash,
            Role = UserRole.Member,
            MemberType = MemberType.Parent,
            Phone = "347 2222222"
        };
        var conti = new User
        {
            FirstName = "Giorgia",
            LastName = "Conti",
            Email = "giorgia.conti@email.com",
            PasswordHash = passwordHash,
            Role = UserRole.Member,
            MemberType = MemberType.AdultAthlete,
            Phone = "349 3333333"
        };
        var ferri = new User
        {
            FirstName = "Laura",
            LastName = "Ferri",
            Email = "laura.ferri@email.com",
            PasswordHash = passwordHash,
            Role = UserRole.Member,
            MemberType = MemberType.Parent,
            Phone = "348 4444444"
        };

        db.Users.AddRange(admin, director, treasurer, coachNeri, coachGalli, coachMarini, gialli, conti, ferri);
        await db.SaveChangesAsync();

        // 4. Sezione Sportiva & Impianti
        var volley = new Section { Name = "Pallavolo", Description = "Settore Giovanile Femminile e Prima Squadra" };
        db.Sections.Add(volley);

        var palazzetto = new Venue
        {
            Name = "Palazzetto dello Sport",
            Address = "Viale dello Sport 1, 00000 Città di esempio",
            Notes = "Campo principale sintetico taraflex, capienza 400 posti a sedere, 4 spogliatoi"
        };
        var palestra = new Venue
        {
            Name = "Palestra Comunale Valle Martella",
            Address = "Via dello Sport 2, 00000 Città di esempio",
            Notes = "Campo sussidiario parquet, utilizzato per allenamenti giovanili e minivolley"
        };
        db.Venues.AddRange(palazzetto, palestra);
        await db.SaveChangesAsync();

        // 5. Squadre Pallavolo TC
        var u13Volley = new Team
        {
            Name = "Under 13 Femminile Volley",
            Category = "Giovanile (Nate 2014-2015)",
            SectionId = volley.Id,
            SeasonId = season2627.Id,
            CoachId = coachNeri.Id,
            AnnualFeeCents = 35000,
            Installments = 2
        };
        var u16fVolley = new Team
        {
            Name = "Under 16 Femminile Volley",
            Category = "Giovanile (Nate 2011-2012)",
            SectionId = volley.Id,
            SeasonId = season2627.Id,
            CoachId = coachGalli.Id,
            AnnualFeeCents = 38000,
            Installments = 2
        };
        var primaDivVolley = new Team
        {
            Name = "Prima Divisione Volley",
            Category = "Campionato Federale FIPAV",
            SectionId = volley.Id,
            SeasonId = season2627.Id,
            CoachId = coachMarini.Id,
            AnnualFeeCents = 42000,
            Installments = 3
        };
        var serieDVolley = new Team
        {
            Name = "Serie D Femminile Volley",
            Category = "Campionato Regionale Senior",
            SectionId = volley.Id,
            SeasonId = season2627.Id,
            CoachId = coachMarini.Id,
            AnnualFeeCents = 45000,
            Installments = 3
        };

        db.Teams.AddRange(u13Volley, u16fVolley, primaDivVolley, serieDVolley);
        await db.SaveChangesAsync();

        // 6. Anagrafica Atleti
        var simone = new Athlete
        {
            FirstName = "Simone",
            LastName = "Gialli",
            BirthDate = new DateTime(2014, 5, 12),
            FiscalCode = "GLLSNO14E12H501Z",
            Gender = "M",
            AccountId = gialli.Id,
            MedicalCertExpiry = new DateTime(2027, 2, 28),
            DefaultSize = "10-12 anni",
            Notes = "Nuovo iscritto, taglia kit verificata"
        };
        var giorgia = new Athlete
        {
            FirstName = "Giorgia",
            LastName = "Conti",
            BirthDate = new DateTime(2003, 9, 21),
            FiscalCode = "CNTGGR03P61H501K",
            Gender = "F",
            AccountId = conti.Id,
            IsSelf = true,
            MedicalCertExpiry = new DateTime(2026, 11, 15),
            DefaultSize = "M",
            Notes = "Capitano Serie D Femminile"
        };
        var matteo = new Athlete
        {
            FirstName = "Matteo",
            LastName = "Ferri",
            BirthDate = new DateTime(2008, 3, 10),
            FiscalCode = "FRRMTT08C10H501Q",
            Gender = "M",
            AccountId = ferri.Id,
            MedicalCertExpiry = new DateTime(2027, 3, 31),
            DefaultSize = "L"
        };
        var sara = new Athlete
        {
            FirstName = "Sara",
            LastName = "Ferri",
            BirthDate = new DateTime(2011, 1, 15),
            FiscalCode = "FRRSRA11A55H501W",
            Gender = "F",
            AccountId = ferri.Id,
            MedicalCertExpiry = new DateTime(2027, 1, 31),
            DefaultSize = "S"
        };
        db.Athletes.AddRange(simone, giorgia, matteo, sara);
        await db.SaveChangesAsync();

        // 7. Tesseramenti & Rate Quota
        var enrSimone = new Enrollment { AthleteId = simone.Id, TeamId = u13Volley.Id, BaseKitSize = "10-12 anni", Status = EnrollmentStatus.Active };
        var enrGiorgia = new Enrollment { AthleteId = giorgia.Id, TeamId = serieDVolley.Id, BaseKitSize = "M", Status = EnrollmentStatus.Active };
        var enrMatteo = new Enrollment { AthleteId = matteo.Id, TeamId = primaDivVolley.Id, BaseKitSize = "L", Status = EnrollmentStatus.Active };
        var enrSara = new Enrollment { AthleteId = sara.Id, TeamId = u16fVolley.Id, BaseKitSize = "S", Status = EnrollmentStatus.Active };
        db.Enrollments.AddRange(enrSimone, enrGiorgia, enrMatteo, enrSara);
        await db.SaveChangesAsync();

        // Rate Simone (1 saldata con ricevuta, 1 futura)
        db.Charges.Add(new Charge
        {
            AthleteId = simone.Id,
            EnrollmentId = enrSimone.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Under 13 Volley – rata 1/2",
            AmountCents = 17500,
            DueDate = new DateTime(2026, 9, 30),
            Status = ChargeStatus.Paid,
            Method = PaymentMethod.Card,
            PaidAt = new DateTime(2026, 9, 28),
            ReceiptNumber = "2026/00001",
            TransactionRef = "ONLINE-CARD-TC-01"
        });
        db.Charges.Add(new Charge
        {
            AthleteId = simone.Id,
            EnrollmentId = enrSimone.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Under 13 Volley – rata 2/2",
            AmountCents = 17500,
            DueDate = new DateTime(2027, 1, 15),
            Status = ChargeStatus.Pending
        });

        // Rate Giorgia (Rata 1 Scaduta -> Sollecito, Rata 2 e 3 future)
        db.Charges.Add(new Charge
        {
            AthleteId = giorgia.Id,
            EnrollmentId = enrGiorgia.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Serie D Volley – rata 1/3",
            AmountCents = 15000,
            DueDate = new DateTime(2026, 10, 15),
            Status = ChargeStatus.Pending
        });
        db.Charges.Add(new Charge
        {
            AthleteId = giorgia.Id,
            EnrollmentId = enrGiorgia.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Serie D Volley – rata 2/3",
            AmountCents = 15000,
            DueDate = new DateTime(2027, 1, 15),
            Status = ChargeStatus.Pending
        });
        db.Charges.Add(new Charge
        {
            AthleteId = giorgia.Id,
            EnrollmentId = enrGiorgia.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Serie D Volley – rata 3/3",
            AmountCents = 15000,
            DueDate = new DateTime(2027, 4, 15),
            Status = ChargeStatus.Pending
        });

        // Rate Matteo Ferri (Rata 1 saldata con bonifico, Rata 2 e 3 pendenti)
        db.Charges.Add(new Charge
        {
            AthleteId = matteo.Id,
            EnrollmentId = enrMatteo.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Prima Divisione Volley – rata 1/3",
            AmountCents = 14000,
            DueDate = new DateTime(2026, 9, 30),
            Status = ChargeStatus.Paid,
            Method = PaymentMethod.BankTransfer,
            PaidAt = new DateTime(2026, 9, 29),
            ReceiptNumber = "2026/00002",
            TransactionRef = "TRN-BPER-994821"
        });
        db.Charges.Add(new Charge
        {
            AthleteId = matteo.Id,
            EnrollmentId = enrMatteo.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Prima Divisione Volley – rata 2/3",
            AmountCents = 14000,
            DueDate = new DateTime(2027, 1, 15),
            Status = ChargeStatus.Pending
        });
        db.Charges.Add(new Charge
        {
            AthleteId = matteo.Id,
            EnrollmentId = enrMatteo.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Prima Divisione Volley – rata 3/3",
            AmountCents = 14000,
            DueDate = new DateTime(2027, 4, 15),
            Status = ChargeStatus.Pending
        });

        // Rate Sara Ferri (Sconto famiglia 10% applicato dal 2° figlio!)
        db.Charges.Add(new Charge
        {
            AthleteId = sara.Id,
            EnrollmentId = enrSara.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Under 16 Volley (Sconto Fratelli 10%) – rata 1/2",
            AmountCents = 17100, // 190€ - 10% = 171€
            DueDate = new DateTime(2026, 9, 30),
            Status = ChargeStatus.Paid,
            Method = PaymentMethod.BankTransfer,
            PaidAt = new DateTime(2026, 9, 29),
            ReceiptNumber = "2026/00003",
            TransactionRef = "TRN-BPER-994822"
        });
        db.Charges.Add(new Charge
        {
            AthleteId = sara.Id,
            EnrollmentId = enrSara.Id,
            Type = ChargeType.Membership,
            Description = "Quota associativa Under 16 Volley (Sconto Fratelli 10%) – rata 2/2",
            AmountCents = 17100,
            DueDate = new DateTime(2027, 1, 15),
            Status = ChargeStatus.Pending
        });

        // 8. Catalogo Materiale Sportivo Ufficiale TC
        var kitGara = new Product
        {
            Name = "Kit Gara Ufficiale (Maglia + Pantaloncino)",
            Category = "Divise",
            PriceCents = 4500,
            Description = "Completo da gara ufficiale TC Volley amaranto e blu navy con logo societario termosaldata.",
            ImageUrl = "https://images.unsplash.com/photo-1518611012118-696072aa579a?auto=format&fit=crop&w=300&q=80"
        };
        var borsa = new Product
        {
            Name = "Borsa Sportiva Ufficiale con Vano Scarpe",
            Category = "Accessori",
            PriceCents = 3000,
            Description = "Borsone societario TC ad alta resistenza con doppio scomparto scarpe e tracolla imbottita.",
            ImageUrl = "https://images.unsplash.com/photo-1553062407-98eeb64c6a62?auto=format&fit=crop&w=300&q=80"
        };
        var felpa = new Product
        {
            Name = "Felpa di Rappresentanza TC",
            Category = "Abbigliamento",
            PriceCents = 3500,
            Description = "Felpa tecnica con zip intera e cappuccio, ideale per trasferte e riscaldamento pre-partita.",
            ImageUrl = "https://images.unsplash.com/photo-1556905055-8f358a7a47b2?auto=format&fit=crop&w=300&q=80"
        };
        var tshirt = new Product
        {
            Name = "T-shirt Allenamento Tecnica Traspirante",
            Category = "Abbigliamento",
            PriceCents = 1800,
            Description = "T-shirt in tessuto traspirante dry-fit per sessioni di allenamento settimanali.",
            ImageUrl = "https://images.unsplash.com/photo-1521572267360-ee0c2909d518?auto=format&fit=crop&w=300&q=80"
        };
        var ginocchiere = new Product
        {
            Name = "Ginocchiere Volley Professionali TC",
            Category = "Protezioni",
            PriceCents = 2200,
            Description = "Ginocchiere ad alto assorbimento d'impatto per parquet e taraflex.",
            ImageUrl = "https://images.unsplash.com/photo-1579952363873-27f3bade9f55?auto=format&fit=crop&w=300&q=80"
        };

        db.Products.AddRange(kitGara, borsa, felpa, tshirt, ginocchiere);
        await db.SaveChangesAsync();

        // Taglie e Giacenze Magazzino
        db.ProductVariants.AddRange(
            new ProductVariant { ProductId = kitGara.Id, Size = "6-8 anni", Stock = 12 },
            new ProductVariant { ProductId = kitGara.Id, Size = "10-12 anni", Stock = 15 },
            new ProductVariant { ProductId = kitGara.Id, Size = "S", Stock = 20 },
            new ProductVariant { ProductId = kitGara.Id, Size = "M", Stock = 18 },
            new ProductVariant { ProductId = kitGara.Id, Size = "L", Stock = 14 },
            new ProductVariant { ProductId = kitGara.Id, Size = "XL", Stock = 5 },
            new ProductVariant { ProductId = borsa.Id, Size = "Taglia Unica", Stock = 25 },
            new ProductVariant { ProductId = felpa.Id, Size = "S", Stock = 8 },
            new ProductVariant { ProductId = felpa.Id, Size = "M", Stock = 10 },
            new ProductVariant { ProductId = felpa.Id, Size = "L", Stock = 7 },
            new ProductVariant { ProductId = felpa.Id, Size = "XL", Stock = 4 },
            new ProductVariant { ProductId = tshirt.Id, Size = "XS", Stock = 10 },
            new ProductVariant { ProductId = tshirt.Id, Size = "S", Stock = 20 },
            new ProductVariant { ProductId = tshirt.Id, Size = "M", Stock = 20 },
            new ProductVariant { ProductId = tshirt.Id, Size = "L", Stock = 15 },
            new ProductVariant { ProductId = tshirt.Id, Size = "XL", Stock = 5 },
            new ProductVariant { ProductId = ginocchiere.Id, Size = "S", Stock = 10 },
            new ProductVariant { ProductId = ginocchiere.Id, Size = "M", Stock = 15 },
            new ProductVariant { ProductId = ginocchiere.Id, Size = "L", Stock = 10 }
        );
        await db.SaveChangesAsync();

        // 8.1 Ordini Materiale & Magazzino di Esempio
        var varKit1012 = await db.ProductVariants.FirstAsync(v => v.ProductId == kitGara.Id && v.Size == "10-12 anni");
        var varFelpaM = await db.ProductVariants.FirstAsync(v => v.ProductId == felpa.Id && v.Size == "M");
        var varBorsa = await db.ProductVariants.FirstAsync(v => v.ProductId == borsa.Id);

        var orderSimone = new Order
        {
            AthleteId = simone.Id,
            PlacedById = gialli.Id,
            Reason = OrderReason.Enrollment,
            Status = OrderStatus.Ready, // Pronto per il ritiro in segreteria
            TotalCents = kitGara.PriceCents,
            Notes = "Kit gara ufficiale tesseramento 2026/27. Preparato e imbustato in segreteria.",
            CreatedAt = DateTime.UtcNow.AddDays(-3),
            Items = new List<OrderItem>
            {
                new OrderItem { VariantId = varKit1012.Id, Quantity = 1, UnitPriceCents = kitGara.PriceCents }
            }
        };

        var orderGiorgia = new Order
        {
            AthleteId = giorgia.Id,
            PlacedById = conti.Id,
            Reason = OrderReason.Extra,
            Status = OrderStatus.Delivered, // Già consegnato
            TotalCents = felpa.PriceCents,
            Notes = "Ritiro effettuato a mano da Giorgia Conti.",
            CreatedAt = DateTime.UtcNow.AddDays(-10),
            Items = new List<OrderItem>
            {
                new OrderItem { VariantId = varFelpaM.Id, Quantity = 1, UnitPriceCents = felpa.PriceCents }
            }
        };

        var orderSara = new Order
        {
            AthleteId = sara.Id,
            PlacedById = ferri.Id,
            Reason = OrderReason.Extra,
            Status = OrderStatus.Paid, // Pagato, da preparare
            TotalCents = borsa.PriceCents,
            Notes = "Richiesta sacca borsone per trasferte.",
            CreatedAt = DateTime.UtcNow.AddDays(-1),
            Items = new List<OrderItem>
            {
                new OrderItem { VariantId = varBorsa.Id, Quantity = 1, UnitPriceCents = borsa.PriceCents }
            }
        };

        db.Orders.AddRange(orderSimone, orderGiorgia, orderSara);
        await db.SaveChangesAsync();

        // 9. Eventi & Calendario Partite / Allenamenti
        var matchU13 = new Event
        {
            Title = "Polisportiva Esempio vs Volley Cave",
            Type = EventType.Match,
            TeamId = u13Volley.Id,
            VenueId = palazzetto.Id,
            StartAt = DateTime.Today.AddDays(7).AddHours(10).AddMinutes(30),
            EndAt = DateTime.Today.AddDays(7).AddHours(12).AddMinutes(30),
            Opponent = "Volley Cave",
            HomeAway = "Casa",
            Notes = "Ritrovo ore 9:45 al Palazzetto con divisa amaranto da gara.",
            ConvocationsSent = true,
            CreatedById = coachNeri.Id
        };
        var matchDF = new Event
        {
            Title = "Polisportiva Esempio vs Volley Frascati",
            Type = EventType.Match,
            TeamId = serieDVolley.Id,
            VenueId = palazzetto.Id,
            StartAt = DateTime.Today.AddDays(6).AddHours(20).AddMinutes(30),
            Opponent = "Volley Frascati",
            HomeAway = "Casa",
            Notes = "Partita Campionato Serie D Femminile - Ingresso libero",
            ConvocationsSent = true,
            CreatedById = coachMarini.Id
        };
        var trainingU13 = new Event
        {
            Title = "Allenamento Under 13 Volley",
            Type = EventType.Training,
            TeamId = u13Volley.Id,
            VenueId = palestra.Id,
            StartAt = DateTime.Today.AddDays(2).AddHours(17).AddMinutes(30),
            EndAt = DateTime.Today.AddDays(2).AddHours(19).AddMinutes(0),
            CreatedById = coachNeri.Id
        };
        db.Events.AddRange(matchU13, matchDF, trainingU13);
        await db.SaveChangesAsync();

        // Presenze & Convocazioni
        db.Attendances.AddRange(
            new Attendance { EventId = matchU13.Id, AthleteId = simone.Id, Convoked = true, Rsvp = RsvpStatus.Confirmed, RespondedAt = DateTime.UtcNow },
            new Attendance { EventId = matchDF.Id, AthleteId = giorgia.Id, Convoked = true, Rsvp = RsvpStatus.Confirmed, RespondedAt = DateTime.UtcNow }
        );

        // 10. Bacheca Notizie
        db.Posts.AddRange(
            new Post
            {
                Title = "Benvenuti nella stagione sportiva 2026/2027!",
                Body = "Tutte le comunicazioni societarie, il pagamento delle quote, gli ordini della divisa e le convocazioni alle partite sono ora gestite su TeamCore. Buona stagione di pallavolo a tutti!",
                AuthorId = admin.Id,
                Pinned = true,
                CreatedAt = DateTime.UtcNow.AddDays(-10)
            },
            new Post
            {
                Title = "Chiusura Impianti Festività",
                Body = "Si comunica che per festività il Palazzetto dello Sport e la Palestra Valle Martella resteranno chiusi. Gli allenamenti riprenderanno regolarmente da lunedì.",
                AuthorId = director.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            new Post
            {
                Title = "Partita di Domenica Under 13 vs Volley Cave",
                Body = "Ragazze, ritrovo alle 9:45 al Palazzetto. Portate il kit gara ufficiale completo, ginocchiere e borraccia. Confermate la presenza su TeamCore.",
                TeamId = u13Volley.Id,
                AuthorId = coachNeri.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            }
        );

        // 11. Notifiche
        db.Notifications.AddRange(
            new Notification
            {
                UserId = gialli.Id,
                Title = "Convocazione: Polisportiva Esempio vs Volley Cave",
                Body = "Simone è convocato per domenica alle 10:30 presso il Palazzetto dello Sport.",
                Link = "/Calendar",
                IsRead = false
            },
            new Notification
            {
                UserId = conti.Id,
                Title = "Promemoria Quota Serie D",
                Body = "Risulta in scadenza la rata della quota associativa annuale.",
                Link = "/Payments",
                IsRead = false
            }
        );

        await db.SaveChangesAsync();
    }
}
