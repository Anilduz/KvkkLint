using KvkkLint.Core;
using KvkkLint.Core.Parsing;

namespace KvkkLint.Tests;

public class ClassificationTests
{
    private static FieldInfo Field(string markup, FileKind kind = FileKind.Html, string name = "t.html") =>
        TemplateParser.Parse($"<form>{markup}</form>", name, kind).Forms.Single().Fields.Single();

    [Theory]
    [InlineData("""<input name="adSoyad">""", PersonalDataKind.Name)]
    [InlineData("""<input name="first_name">""", PersonalDataKind.Name)]
    [InlineData("""<input placeholder="Adınız">""", PersonalDataKind.Name)]
    [InlineData("""<input name="ePosta">""", PersonalDataKind.Email)]
    [InlineData("""<input placeholder="E-posta adresiniz">""", PersonalDataKind.Email)]
    [InlineData("""<input type="tel" name="x">""", PersonalDataKind.Phone)]
    [InlineData("""<input name="gsmNo">""", PersonalDataKind.Phone)]
    [InlineData("""<input name="TCKimlikNo">""", PersonalDataKind.NationalId)]
    [InlineData("""<input name="dogumTarihi" type="date">""", PersonalDataKind.BirthDate)]
    [InlineData("""<input autocomplete="bday">""", PersonalDataKind.BirthDate)]
    [InlineData("""<input name="iban">""", PersonalDataKind.Iban)]
    [InlineData("""<input name="aracPlaka">""", PersonalDataKind.LicensePlate)]
    [InlineData("""<textarea name="teslimatAdresi"></textarea>""", PersonalDataKind.Address)]
    [InlineData("""<label>ADRES <input name="a1"></label>""", PersonalDataKind.Address)]
    [InlineData("""<input name="companyName">""", PersonalDataKind.None)]
    [InlineData("""<input name="mesaj">""", PersonalDataKind.None)]
    public void Fields_are_classified(string markup, PersonalDataKind expected)
    {
        Assert.Equal(expected, Field(markup).Personal);
    }

    [Fact]
    public void Turkish_dotted_capital_I_folds_correctly()
    {
        Assert.Equal(PersonalDataKind.Name, Field("""<label>İSİM <input name="f1"></label>""").Personal);
        Assert.Equal(SpecialCategory.Religion, Field("""<label>DİNİNİZ <input name="f2"></label>""").Special);
    }

    [Fact]
    public void Label_for_attribute_is_used()
    {
        var parsed = TemplateParser.Parse("""<form><label for="x">Telefon numaranız</label><input id="x"></form>""", "t.html", FileKind.Html);
        var field = parsed.Forms[0].Fields[0];
        Assert.Equal(PersonalDataKind.Phone, field.Personal);
        Assert.Contains("Telefon", field.Label);
    }

    [Fact]
    public void Hidden_and_submit_inputs_are_skipped()
    {
        var parsed = TemplateParser.Parse("""<form><input type="hidden" name="email"><input type="submit" value="Gönder"></form>""", "t.html", FileKind.Html);
        Assert.Empty(parsed.Forms[0].Fields);
    }
}

public class TemplateParserTests
{
    [Fact]
    public void Html_line_numbers_are_reported()
    {
        var parsed = TemplateParser.Parse("<p>a</p>\n\n<form>\n  <input name=\"email\">\n</form>", "t.html", FileKind.Html);
        Assert.Equal(3, parsed.Forms[0].Line);
        Assert.Equal(4, parsed.Forms[0].Fields[0].Line);
    }

    [Fact]
    public void Jsx_multiline_expressions_keep_line_numbers()
    {
        var tsx = """
            export function A() {
              return (
                <form onSubmit={(e) => {
                  e.preventDefault();
                  send();
                }}>
                  <input name="email" />
                </form>
              );
            }
            """;
        var parsed = TemplateParser.Parse(tsx, "A.tsx", FileKind.Jsx);
        Assert.Equal(3, parsed.Forms[0].Line);
        Assert.Equal(7, parsed.Forms[0].Fields[0].Line);
    }

    [Fact]
    public void React_hook_form_register_becomes_name_and_required()
    {
        var parsed = TemplateParser.Parse("""<form><input type="checkbox" {...register("kvkkOnay", { required: "Zorunlu" })} /></form>""", "A.tsx", FileKind.Jsx);
        var field = parsed.Forms[0].Fields[0];
        Assert.True(field.IsRequired);
        Assert.Contains("kvkkOnay", field.Descriptor);
    }

    [Fact]
    public void Jsx_self_closing_textarea_does_not_swallow_the_rest()
    {
        var parsed = TemplateParser.Parse("""<form><Textarea name="mesaj" /><input name="telefon" /></form>""", "A.jsx", FileKind.Jsx);
        Assert.Equal(2, parsed.Forms[0].Fields.Count);
    }

    [Fact]
    public void Next_link_component_counts_as_a_link()
    {
        var parsed = TemplateParser.Parse("""<form><input name="email" /><Link href={"/kvkk"}>KVKK</Link></form>""", "A.tsx", FileKind.Jsx);
        Assert.Contains(parsed.Forms[0].Links, l => l.Href == "/kvkk");
    }

    [Fact]
    public void Vue_template_content_is_parsed()
    {
        var vue = "<template>\n  <form>\n    <input v-model=\"form.telefon\" />\n    <router-link to=\"/aydinlatma\">Aydınlatma</router-link>\n  </form>\n</template>";
        var parsed = TemplateParser.Parse(vue, "A.vue", FileKind.Vue);
        var form = Assert.Single(parsed.Forms);
        Assert.Equal(2, form.Line);
        Assert.Equal(PersonalDataKind.Phone, form.Fields[0].Personal);
        Assert.Contains(form.Links, l => l.Href == "/aydinlatma");
    }

    [Fact]
    public void Blazor_edit_form_components_are_mapped()
    {
        var razor = """
            @* a comment
               spanning lines *@
            <EditForm Model="model">
                <InputText @bind-Value="model.Email" />
                <InputCheckbox @bind-Value="model.Iys" checked />
            </EditForm>
            """;
        var parsed = TemplateParser.Parse(razor, "A.razor", FileKind.Razor);
        var form = Assert.Single(parsed.Forms);
        Assert.Equal(3, form.Line);
        Assert.Equal(PersonalDataKind.Email, form.Fields[0].Personal);
        Assert.True(form.Fields[1].IsCheckbox);
    }

    [Fact]
    public void Razor_asp_for_is_used_as_field_name()
    {
        var parsed = TemplateParser.Parse("""<form method="post"><input asp-for="Input.PhoneNumber" /></form>""", "A.cshtml", FileKind.Razor);
        Assert.Equal(PersonalDataKind.Phone, parsed.Forms[0].Fields[0].Personal);
    }

    [Theory]
    [InlineData("tsx", FileKind.Jsx)]
    [InlineData(".vue", FileKind.Vue)]
    [InlineData("cshtml", FileKind.Razor)]
    [InlineData("razor", FileKind.Razor)]
    [InlineData(null, FileKind.Html)]
    [InlineData("weird", FileKind.Html)]
    public void File_kind_from_name(string? value, FileKind expected)
    {
        Assert.Equal(expected, TemplateParser.KindFromName(value));
    }
}
