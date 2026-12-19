namespace KvkkLint.Core;

/// <summary>Ordinary personal data a form field can collect.</summary>
public enum PersonalDataKind
{
    None,
    NationalId,
    Email,
    Phone,
    BirthDate,
    Iban,
    LicensePlate,
    Name,
    Address,
}

/// <summary>Special categories of personal data listed in KVKK article 6.</summary>
public enum SpecialCategory
{
    None,
    Health,
    Religion,
    Biometric,
    Genetic,
    Political,
    TradeUnion,
    Criminal,
    Ethnicity,
    SexualLife,
    Dress,
    Association,
}

/// <summary>The keyword lists behind field and consent classification.</summary>
internal static class Vocabulary
{
    // Ordered: the first matching kind wins (an "e-posta adresi" is an email, not an address).
    public static readonly (PersonalDataKind Kind, KeywordSet Words)[] Personal =
    [
        (PersonalDataKind.NationalId, new("tc", "tckn*", "tcno*", "tckimlik*", "tc kimlik*", "tc no*", "kimlik no*", "kimlik numara*", "kimlik*", "national id*", "nationalid*", "identity number*", "id number*", "vatandaslik numara*")),
        (PersonalDataKind.Email, new("email*", "e mail*", "e posta*", "eposta*", "mail*")),
        (PersonalDataKind.Phone, new("tel", "telefon*", "phone*", "gsm*", "cep", "ceptel*", "mobile*", "cellphone*", "tel national", "tel no")),
        (PersonalDataKind.BirthDate, new("dogum*", "birth*", "birthday*", "dob", "bday*")),
        (PersonalDataKind.Iban, new("iban*")),
        (PersonalDataKind.LicensePlate, new("plaka*", "plate*", "license plate*")),
        (PersonalDataKind.Name, new("ad", "adi", "adin", "adiniz", "adsoyad*", "isim*", "isminiz", "soyad*", "soyisim*", "name", "names", "firstname*", "lastname*", "fullname*", "surname*", "given name", "family name", "your name", "full name", "first name", "last name", "fname", "lname")),
        (PersonalDataKind.Address, new("adres*", "address*", "street*", "sokak*", "mahalle*", "cadde*", "postcode*", "postal*", "zip", "zipcode*", "posta kod*", "postakod*")),
    ];

    /// <summary>Tokens that mean "this name/address is not about a person" (company name, file name...).</summary>
    public static readonly KeywordSet NotAPersonsName = new(
        "company*", "firma*", "sirket*", "kurum*", "product*", "urun*", "file*", "dosya*", "user", "username*", "kullanici*", "domain*", "alan adi*", "web*", "url", "ip", "proje*", "project*", "kategori*", "category*", "event*", "etkinlik*");

    public static readonly (SpecialCategory Category, KeywordSet Words)[] Special =
    [
        (SpecialCategory.Health, new("saglik*", "health*", "hastalik*", "disease*", "illness*", "kan grub*", "blood*", "alerji*", "allerji*", "allerg*", "ilac*", "medication*", "medical*", "tibbi*", "engellilik*", "engel durum*", "disabilit*", "kronik*", "diagnos*", "recete*", "prescription*", "hamile*", "pregnan*", "rahatsizlik*", "teshis*", "ameliyat*", "surgery*")),
        (SpecialCategory.Religion, new("din", "dini*", "dinsel*", "dininiz*", "religio*", "mezhep*", "mezheb*", "inanc*", "belief*", "faith")),
        (SpecialCategory.Biometric, new("biyometri*", "biometri*", "parmak izi*", "parmakizi*", "fingerprint*", "yuz tanima*", "face id", "faceid*", "retina*", "iris", "avuc ici*")),
        (SpecialCategory.Genetic, new("genetik*", "genetic*", "dna")),
        (SpecialCategory.Political, new("siyasi*", "political*", "parti uye*", "party member*", "politik*")),
        (SpecialCategory.TradeUnion, new("sendika*", "trade union*", "union member*")),
        (SpecialCategory.Criminal, new("ceza mahkum*", "mahkumiyet*", "sabika*", "adli sicil*", "criminal*", "conviction*", "guvenlik tedbir*")),
        (SpecialCategory.Ethnicity, new("irk", "irki*", "irkiniz*", "etnik*", "ethnic*", "race", "racial*", "kokeni*")),
        (SpecialCategory.SexualLife, new("cinsel*", "sexual*", "sex life")),
        (SpecialCategory.Dress, new("kilik kiyafet*", "kilik ve kiyafet*")),
        (SpecialCategory.Association, new("dernek uye*", "vakif uye*", "association member*")),
    ];

    /// <summary>A link or text that points at an aydınlatma metni / privacy notice.</summary>
    public static readonly KeywordSet PrivacyNoticeLink = new(
        "aydinlatma*", "kvkk*", "gizlilik*", "privacy*", "kisisel veri*", "kisiselveri*", "personal data*", "data protection*", "veri koruma*");

    /// <summary>Consent checkbox texts that acknowledge the aydınlatma metni / privacy notice.</summary>
    public static readonly KeywordSet NoticeAcknowledgement = new(
        "aydinlatma*", "gizlilik*", "privacy*", "kvkk metn*", "kvkk bilgilendirme*", "information notice*", "bilgilendirildim*", "bilgilendirme metn*");

    public static readonly KeywordSet ExplicitConsent = new(
        "acik riza*", "riza*", "explicit consent*", "consent to the processing*", "consent to processing*", "consent to process*", "isbu riza*");

    public static readonly KeywordSet Commercial = new(
        "ticari*", "elektronik ileti*", "iys", "kampanya*", "bulten*", "ebulten*", "newsletter*", "marketing*", "pazarlama*", "promosyon*", "promotion*", "promotional*", "firsat*", "indirim*", "reklam*", "special offer*", "offers", "duyuru*", "commercial*");

    public static readonly KeywordSet Terms = new(
        "kullanim kosul*", "uyelik sozlesme*", "sozlesme*", "terms*", "conditions*", "hizmet kosul*", "satis sozlesme*");

    public static readonly KeywordSet GenericConsent = new(
        "onay*", "kabul*", "agree*", "accept*", "consent*", "izin*", "okudum*", "anladim*", "opt in*", "optin*", "subscribe*", "abone*");

    /// <summary>Words that state why a field (usually TC kimlik no) is being asked for.</summary>
    public static readonly KeywordSet Purpose = new(
        "amac*", "purpose*", "neden*", "why we*", "gerekli*", "gereklidir*", "required by law*", "fatura*", "e arsiv*", "earsiv*", "e fatura*", "yasal*", "zorunlu*", "mevzuat*", "kimlik dogrulama*", "dogrulama amac*", "verification*", "legal*", "kanun*", "vergi*", "sigorta*", "noter*");

    /// <summary>Phrases that refer to special-category data as a whole.</summary>
    public static readonly KeywordSet SpecialDataPhrase = new(
        "ozel nitelikli*", "special categor*", "sensitive data*", "sensitive personal*", "hassas veri*");

    public static PersonalDataKind ClassifyPersonal(IReadOnlyList<string> tokens)
    {
        foreach (var (kind, words) in Personal)
        {
            if (!words.Matches(tokens))
            {
                continue;
            }

            if (kind is PersonalDataKind.Name or PersonalDataKind.Address && NotAPersonsName.Matches(tokens))
            {
                continue;
            }

            return kind;
        }

        return PersonalDataKind.None;
    }

    public static SpecialCategory ClassifySpecial(IReadOnlyList<string> tokens)
    {
        foreach (var (category, words) in Special)
        {
            if (words.Matches(tokens))
            {
                return category;
            }
        }

        return SpecialCategory.None;
    }
}
