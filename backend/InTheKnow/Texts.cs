using System.Globalization;

namespace InTheKnow;

// Every fixed text of emails and the /n/ pages, in English and Dutch (research R9). Both languages have the same keys (SC-009).
static class Texts
{
    static readonly Dictionary<string, Dictionary<string, string>> All = new()
    {
        ["en"] = new()
        {
            ["subject.confirmation"] = "Confirm your InTheKnow notifications",
            ["subject.change"] = "1 timetable change – {0}",
            ["subject.changes"] = "{0} timetable changes – {1}",
            ["subject.changesCalendars"] = "{0} timetable changes in {1} calendars",
            ["subject.test"] = "InTheKnow test notification",

            ["confirmation.intro"] = "A student added this email address to InTheKnow to receive notifications about their timetable changes.",
            ["confirmation.confirm"] = "Confirm notifications for this address",
            ["confirmation.decline"] = "This wasn't me",
            ["confirmation.expiry"] = "The confirmation link expires after 48 hours. If you did not expect this email, choose \"This wasn't me\" and this address gets no more email from InTheKnow for this student.",

            ["changes.settings"] = "Notification settings for this calendar",
            ["changes.lowPriority"] = "low priority",
            ["changes.detectedAt"] = "detected at {0}",
            ["changes.more"] = "and {0} more changes",
            ["changes.footer"] = "You receive this email because this address was confirmed for InTheKnow timetable notifications. To stop these notifications to this address, use the link below or your mail client's unsubscribe option.",

            ["test.body"] = "This is a test notification from InTheKnow. It contains no changes.",
            ["test.settings"] = "Notification settings",

            // Notifications on devices (specs/019 contracts/device.md § Message).
            ["push.changed"] = "{0} changed",
            ["push.test.title"] = "Notifications work",
            ["push.test.body"] = "Timetable changes will appear here.",

            ["kind.added"] = "Added",
            ["kind.removed"] = "Removed",
            ["kind.name"] = "Name",
            ["kind.time"] = "Time",
            ["kind.status"] = "Status",
            ["kind.location"] = "Location",
            ["kind.description"] = "Description",
            ["kind.activityType"] = "Activity type",
            ["kind.rooms"] = "Rooms",
            ["kind.teachers"] = "Teachers",
            ["kind.groups"] = "Groups",

            ["page.confirm.title"] = "Confirm notifications",
            ["page.confirm.text"] = "Confirm timetable notifications from InTheKnow for this address.",
            ["page.confirm.button"] = "Confirm",
            ["page.decline.title"] = "This wasn't me",
            ["page.decline.text"] = "If you did not add this address, this address gets no more email from InTheKnow for this student.",
            ["page.decline.button"] = "This wasn't me",
            ["page.unsubscribe.title"] = "Unsubscribe",
            ["page.unsubscribe.text"] = "Stop these notifications to this address.",
            ["page.unsubscribe.button"] = "Unsubscribe",
            ["page.confirm.done"] = "Notifications are confirmed for this address.",
            ["page.decline.done"] = "Done. This address gets no more email from InTheKnow for this student.",
            ["page.unsubscribe.done"] = "Done. These notifications are no longer sent to this address.",
            ["page.alreadyDone"] = "This address is already confirmed. Nothing changed.",
            ["page.expired"] = "This link has expired. Request a new confirmation email in InTheKnow.",
            ["page.declined"] = "This is not possible: this address chose \"This wasn't me\". Nothing changed.",
            ["page.unavailable"] = "This is not available right now. Try again later. Nothing changed.",
            ["page.notFound.title"] = "Link not valid",
            ["page.notFound.text"] = "This link is not valid.",
            // 004 contracts/account-emails.md. {0}: remaining (recoveryCodeUsed), type (methodAdded/Removed), expiry date (invite).
            ["account.confirm.subject"] = "Confirm your InTheKnow account",
            ["account.confirm.body"] = "Someone signed up for InTheKnow with this email address. Open the link and enter your password to confirm the account. The link is valid for 24 hours.",
            ["account.confirm.action"] = "Confirm my account",
            ["account.signUpAttempt.subject"] = "Someone tried to sign up with your InTheKnow address",
            ["account.signUpAttempt.body"] = "Someone tried to create an InTheKnow account with this email address, but it already has one. Nothing was changed. If you forgot your password, you can reset it on the sign-in page.",
            ["account.reset.subject"] = "Reset your InTheKnow password",
            ["account.reset.body"] = "Someone asked to reset the password of your InTheKnow account. Open the link to choose a new password. The link is valid for 1 hour. Your password stays the same until you choose a new one.",
            ["account.reset.action"] = "Choose a new password",
            ["account.passwordChanged.subject"] = "Your InTheKnow password was changed",
            ["account.passwordChanged.body"] = "The password of your InTheKnow account was changed, and your other devices were signed out.",
            ["account.emailChange.subject"] = "Confirm your new email address for InTheKnow",
            ["account.emailChange.body"] = "Someone asked to use this email address for their InTheKnow account. Open the link to confirm it. The link is valid for 24 hours. Until then, the account keeps its current address.",
            ["account.emailChange.action"] = "Confirm this address",
            ["account.emailChangeNotice.subject"] = "The email address of your InTheKnow account is being changed",
            ["account.emailChangeNotice.body"] = "Someone asked to change the email address of your InTheKnow account. It changes only when the new address is confirmed.",
            ["account.twoFactorOn.subject"] = "Two-step verification is on for your InTheKnow account",
            ["account.twoFactorOn.body"] = "Two-step verification with an authenticator app was turned on for your InTheKnow account. Keep your recovery codes in a safe place.",
            ["account.twoFactorOff.subject"] = "Two-step verification is off for your InTheKnow account",
            ["account.twoFactorOff.body"] = "Two-step verification was turned off for your InTheKnow account, and your other devices were signed out.",
            ["account.twoFactorOffByAdmin.subject"] = "An admin turned off two-step verification for your InTheKnow account",
            ["account.twoFactorOffByAdmin.body"] = "An admin removed two-step verification from your InTheKnow account, and all your devices were signed out. Sign in again and turn it back on.",
            ["account.recoveryCodeUsed.subject"] = "A recovery code was used for your InTheKnow account",
            ["account.recoveryCodeUsed.body"] = "A recovery code was used to sign in to your InTheKnow account. You have {0} recovery codes left.",
            ["account.methodAdded.subject"] = "A sign-in method was added to your InTheKnow account",
            ["account.methodAdded.body"] = "The sign-in method \"{0}\" was added to your InTheKnow account.",
            ["account.methodRemoved.subject"] = "A sign-in method was removed from your InTheKnow account",
            ["account.methodRemoved.body"] = "The sign-in method \"{0}\" was removed from your InTheKnow account, and the devices signed in with it were signed out.",
            ["account.roleChanged.subject"] = "Your InTheKnow role was changed",
            ["account.roleChanged.body.admin"] = "Your InTheKnow account is now an admin. The admin pages open once two-step verification is on for your account.",
            ["account.roleChanged.body.user"] = "Your InTheKnow account is no longer an admin.",
            ["account.disabled.subject"] = "Your InTheKnow account was disabled",
            ["account.disabled.body"] = "An admin disabled your InTheKnow account. You cannot sign in and get no timetable notifications until it is enabled again.",
            ["account.enabled.subject"] = "Your InTheKnow account was enabled again",
            ["account.enabled.body"] = "An admin enabled your InTheKnow account again. You can sign in, and new timetable changes are notified again.",
            ["account.deleted.subject"] = "Your InTheKnow account was deleted",
            ["account.deleted.body"] = "Your InTheKnow account and everything in it were deleted. This is the last email about it.",
            ["account.invite.subject"] = "You are invited to InTheKnow",
            ["account.invite.body.user"] = "You are invited to create an account on InTheKnow, which tells you about changes in your timetable. Open the link to choose a password. The invitation is valid until {0}.",
            ["account.invite.body.admin"] = "You are invited to create an admin account on InTheKnow. Open the link to choose a password. The admin pages open once two-step verification is on. The invitation is valid until {0}.",
            ["account.invite.action"] = "Accept the invitation",
            ["account.linkFallback"] = "Button not working? Copy this link into your browser:",
            ["account.footer"] = "If you did not expect this email, you can ignore it; if something changed in your account that you did not do, reset your password or reply to this email to reach the operator.",
        },
        ["nl"] = new()
        {
            ["subject.confirmation"] = "Bevestig je InTheKnow-meldingen",
            ["subject.change"] = "1 roosterwijziging – {0}",
            ["subject.changes"] = "{0} roosterwijzigingen – {1}",
            ["subject.changesCalendars"] = "{0} roosterwijzigingen in {1} roosters",
            ["subject.test"] = "InTheKnow-testmelding",

            ["confirmation.intro"] = "Een student heeft dit e-mailadres aan InTheKnow toegevoegd om meldingen over zijn of haar roosterwijzigingen te krijgen.",
            ["confirmation.confirm"] = "Meldingen voor dit adres bevestigen",
            ["confirmation.decline"] = "Dit was ik niet",
            ["confirmation.expiry"] = "De bevestigingslink verloopt na 48 uur. Verwachtte je deze e-mail niet, kies dan \"Dit was ik niet\" en dit adres krijgt geen e-mail meer van InTheKnow voor deze student.",

            ["changes.settings"] = "Meldingsinstellingen voor dit rooster",
            ["changes.lowPriority"] = "lage prioriteit",
            ["changes.detectedAt"] = "gevonden op {0}",
            ["changes.more"] = "en nog {0} wijzigingen",
            ["changes.footer"] = "Je krijgt deze e-mail omdat dit adres is bevestigd voor roostermeldingen van InTheKnow. Gebruik de link hieronder of de afmeldoptie van je mailprogramma om deze meldingen naar dit adres te stoppen.",

            ["test.body"] = "Dit is een testmelding van InTheKnow. Er staan geen wijzigingen in.",
            ["test.settings"] = "Meldingsinstellingen",

            ["push.changed"] = "{0} gewijzigd",
            ["push.test.title"] = "Meldingen werken",
            ["push.test.body"] = "Roosterwijzigingen verschijnen hier.",

            ["kind.added"] = "Toegevoegd",
            ["kind.removed"] = "Verwijderd",
            ["kind.name"] = "Naam",
            ["kind.time"] = "Tijd",
            ["kind.status"] = "Status",
            ["kind.location"] = "Locatie",
            ["kind.description"] = "Beschrijving",
            ["kind.activityType"] = "Soort activiteit",
            ["kind.rooms"] = "Lokalen",
            ["kind.teachers"] = "Docenten",
            ["kind.groups"] = "Groepen",

            ["page.confirm.title"] = "Meldingen bevestigen",
            ["page.confirm.text"] = "Bevestig roostermeldingen van InTheKnow voor dit adres.",
            ["page.confirm.button"] = "Bevestigen",
            ["page.decline.title"] = "Dit was ik niet",
            ["page.decline.text"] = "Heb je dit adres niet toegevoegd, dan krijgt dit adres geen e-mail meer van InTheKnow voor deze student.",
            ["page.decline.button"] = "Dit was ik niet",
            ["page.unsubscribe.title"] = "Afmelden",
            ["page.unsubscribe.text"] = "Stop deze meldingen naar dit adres.",
            ["page.unsubscribe.button"] = "Afmelden",
            ["page.confirm.done"] = "Meldingen zijn bevestigd voor dit adres.",
            ["page.decline.done"] = "Gelukt. Dit adres krijgt geen e-mail meer van InTheKnow voor deze student.",
            ["page.unsubscribe.done"] = "Gelukt. Deze meldingen worden niet meer naar dit adres gestuurd.",
            ["page.alreadyDone"] = "Dit adres is al bevestigd. Er is niets veranderd.",
            ["page.expired"] = "Deze link is verlopen. Vraag in InTheKnow een nieuwe bevestigingsmail aan.",
            ["page.declined"] = "Dit kan niet: voor dit adres is \"Dit was ik niet\" gekozen. Er is niets veranderd.",
            ["page.unavailable"] = "Dit kan nu even niet. Probeer het later opnieuw. Er is niets veranderd.",
            ["page.notFound.title"] = "Link niet geldig",
            ["page.notFound.text"] = "Deze link is niet geldig.",
            ["account.confirm.subject"] = "Bevestig je InTheKnow-account",
            ["account.confirm.body"] = "Iemand heeft zich met dit e-mailadres aangemeld bij InTheKnow. Open de link en vul je wachtwoord in om het account te bevestigen. De link is 24 uur geldig.",
            ["account.confirm.action"] = "Mijn account bevestigen",
            ["account.signUpAttempt.subject"] = "Iemand probeerde zich aan te melden met je InTheKnow-adres",
            ["account.signUpAttempt.body"] = "Iemand probeerde een InTheKnow-account te maken met dit e-mailadres, maar dat heeft er al een. Er is niets veranderd. Ben je je wachtwoord vergeten, dan kun je het op de aanmeldpagina opnieuw instellen.",
            ["account.reset.subject"] = "Stel je InTheKnow-wachtwoord opnieuw in",
            ["account.reset.body"] = "Iemand heeft gevraagd het wachtwoord van je InTheKnow-account opnieuw in te stellen. Open de link om een nieuw wachtwoord te kiezen. De link is 1 uur geldig. Je wachtwoord blijft hetzelfde tot je een nieuw kiest.",
            ["account.reset.action"] = "Kies een nieuw wachtwoord",
            ["account.passwordChanged.subject"] = "Je InTheKnow-wachtwoord is gewijzigd",
            ["account.passwordChanged.body"] = "Het wachtwoord van je InTheKnow-account is gewijzigd, en je andere apparaten zijn afgemeld.",
            ["account.emailChange.subject"] = "Bevestig je nieuwe e-mailadres voor InTheKnow",
            ["account.emailChange.body"] = "Iemand wil dit e-mailadres gebruiken voor zijn of haar InTheKnow-account. Open de link om het te bevestigen. De link is 24 uur geldig. Tot dan houdt het account zijn huidige adres.",
            ["account.emailChange.action"] = "Dit adres bevestigen",
            ["account.emailChangeNotice.subject"] = "Het e-mailadres van je InTheKnow-account wordt gewijzigd",
            ["account.emailChangeNotice.body"] = "Iemand heeft gevraagd het e-mailadres van je InTheKnow-account te wijzigen. Het verandert pas als het nieuwe adres is bevestigd.",
            ["account.twoFactorOn.subject"] = "Verificatie in twee stappen staat aan voor je InTheKnow-account",
            ["account.twoFactorOn.body"] = "Verificatie in twee stappen met een authenticator-app is aangezet voor je InTheKnow-account. Bewaar je herstelcodes op een veilige plek.",
            ["account.twoFactorOff.subject"] = "Verificatie in twee stappen staat uit voor je InTheKnow-account",
            ["account.twoFactorOff.body"] = "Verificatie in twee stappen is uitgezet voor je InTheKnow-account, en je andere apparaten zijn afgemeld.",
            ["account.twoFactorOffByAdmin.subject"] = "Een beheerder heeft verificatie in twee stappen uitgezet voor je InTheKnow-account",
            ["account.twoFactorOffByAdmin.body"] = "Een beheerder heeft verificatie in twee stappen van je InTheKnow-account verwijderd, en al je apparaten zijn afgemeld. Meld je opnieuw aan en zet het weer aan.",
            ["account.recoveryCodeUsed.subject"] = "Er is een herstelcode gebruikt voor je InTheKnow-account",
            ["account.recoveryCodeUsed.body"] = "Er is een herstelcode gebruikt om je aan te melden bij je InTheKnow-account. Je hebt nog {0} herstelcodes.",
            ["account.methodAdded.subject"] = "Er is een aanmeldmethode toegevoegd aan je InTheKnow-account",
            ["account.methodAdded.body"] = "De aanmeldmethode \"{0}\" is toegevoegd aan je InTheKnow-account.",
            ["account.methodRemoved.subject"] = "Er is een aanmeldmethode verwijderd uit je InTheKnow-account",
            ["account.methodRemoved.body"] = "De aanmeldmethode \"{0}\" is verwijderd uit je InTheKnow-account, en de apparaten die ermee waren aangemeld zijn afgemeld.",
            ["account.roleChanged.subject"] = "Je rol in InTheKnow is gewijzigd",
            ["account.roleChanged.body.admin"] = "Je InTheKnow-account is nu beheerder. De beheerpagina's gaan open zodra verificatie in twee stappen aanstaat voor je account.",
            ["account.roleChanged.body.user"] = "Je InTheKnow-account is geen beheerder meer.",
            ["account.disabled.subject"] = "Je InTheKnow-account is geblokkeerd",
            ["account.disabled.body"] = "Een beheerder heeft je InTheKnow-account geblokkeerd. Je kunt je niet aanmelden en krijgt geen roostermeldingen tot het weer wordt vrijgegeven.",
            ["account.enabled.subject"] = "Je InTheKnow-account is weer vrijgegeven",
            ["account.enabled.body"] = "Een beheerder heeft je InTheKnow-account weer vrijgegeven. Je kunt je aanmelden, en nieuwe roosterwijzigingen worden weer gemeld.",
            ["account.deleted.subject"] = "Je InTheKnow-account is verwijderd",
            ["account.deleted.body"] = "Je InTheKnow-account en alles erin zijn verwijderd. Dit is de laatste e-mail erover.",
            ["account.invite.subject"] = "Je bent uitgenodigd voor InTheKnow",
            ["account.invite.body.user"] = "Je bent uitgenodigd om een account te maken bij InTheKnow, dat je laat weten wanneer je rooster verandert. Open de link om een wachtwoord te kiezen. De uitnodiging is geldig tot {0}.",
            ["account.invite.body.admin"] = "Je bent uitgenodigd om een beheerdersaccount te maken bij InTheKnow. Open de link om een wachtwoord te kiezen. De beheerpagina's gaan open zodra verificatie in twee stappen aanstaat. De uitnodiging is geldig tot {0}.",
            ["account.invite.action"] = "Uitnodiging accepteren",
            ["account.linkFallback"] = "Werkt de knop niet? Kopieer deze link naar je browser:",
            ["account.footer"] = "Verwachtte je deze e-mail niet, dan kun je hem negeren; is er iets in je account veranderd dat je niet zelf deed, stel dan je wachtwoord opnieuw in of beantwoord deze e-mail om de beheerder te bereiken.",
        },
    };

    public static string Get(string language, string key) => All[language][key]; // KeyNotFoundException on an unknown key

    public static string Format(string language, string key, params object[] args) =>
        string.Format(Culture(language), Get(language, key), args);

    public static string Date(string language, TimeZoneInfo zone, DateTimeOffset t, bool year = true) =>
        TimeZoneInfo.ConvertTime(t, zone).ToString(year ? "ddd d MMM yyyy HH:mm" : "ddd d MMM HH:mm", Culture(language));

    // IANA ids only: on Linux .NET also resolves Windows ids, which are rejected (research R9).
    public static TimeZoneInfo? FindTimeZone(string id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var z) && z.HasIanaId ? z : null;

    public static IReadOnlyCollection<string> Keys(string language) => All[language].Keys;

    static CultureInfo Culture(string language) => CultureInfo.GetCultureInfo(language == "nl" ? "nl-NL" : "en-GB");
}
