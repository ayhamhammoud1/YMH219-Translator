using System.Runtime.InteropServices;
using System.Text;
using Translator.Core;

namespace Translator.App;

public sealed class CeviriFormu : Form
{
    private static readonly Dil[] Diller =
    [
        new("ar", "Arapça", true), new("de", "Almanca"), new("en", "İngilizce"),
        new("es", "İspanyolca"), new("fr", "Fransızca"), new("it", "İtalyanca"), new("tr", "Türkçe")
    ];

    private static readonly Color Lacivert = Color.FromArgb(18, 37, 54);
    private static readonly Color Yesil = Color.FromArgb(0, 105, 94);
    private static readonly Color Gri = Color.FromArgb(66, 82, 94);
    private static readonly Color Kirmizi = Color.FromArgb(159, 39, 47);

    private readonly CeviriServisi servis;
    private readonly CancellationTokenSource kapanis = new();
    private readonly ComboBox kaynak = DilMenusu("Kaynak dil");
    private readonly ComboBox hedef = DilMenusu("Hedef dil");
    private readonly TextBox girdi = MetinKutusu("Çevrilecek metin");
    private readonly TextBox cikti = MetinKutusu("Çeviri sonucu", saltOkunur: true);
    private readonly Button cevir = Dugme("Çevir", anaDugme: true);
    private readonly Button degistir = Dugme("⇄");
    private readonly Button kopyala = Dugme("Kopyala");
    private readonly Label durum = Etiket("", 10, Gri);
    private readonly Label sayac = Etiket("", 10, Gri);
    private readonly ProgressBar ilerleme = new() { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee, Visible = false };

    public CeviriFormu(CeviriServisi servis)
    {
        this.servis = servis;
        Text = "Çok Dilli Çeviri";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(920, 600);
        MinimumSize = new Size(710, 510);
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(238, 243, 247);

        ArayuzuKur();
        kaynak.SelectedIndex = 2;
        hedef.SelectedIndex = 6;
        kopyala.Click += (_, _) => SonucuKopyala();
        degistir.Click += (_, _) => DilleriDegistir();
        cevir.Click += async (_, _) => await CevirAsync();
        girdi.TextChanged += (_, _) => GirdiDegisti();
        kaynak.SelectedIndexChanged += (_, _) => GirdiDegisti();
        hedef.SelectedIndexChanged += (_, _) => GirdiDegisti();
        Shown += (_, _) => girdi.Focus();
        FormClosing += (_, _) => kapanis.Cancel();
        FormClosed += (_, _) => kapanis.Dispose();
        GirdiDegisti();
    }

    private void ArayuzuKur()
    {
        var govde = Tablo(1, 2);
        govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 118));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(govde);

        var ust = Tablo(1, 2);
        ust.BackColor = Lacivert;
        ust.Padding = new Padding(28, 18, 28, 12);
        ust.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        ust.Controls.Add(Etiket("Çok Dilli Çeviri", 26, Color.White, kalin: true), 0, 0);
        ust.Controls.Add(Etiket("Kaynak ve hedef dili seçin, ardından çevrilecek metni yazın.", 11,
            Color.FromArgb(202, 218, 228)), 0, 1);
        govde.Controls.Add(ust, 0, 0);

        var icerik = Tablo(2, 5);
        icerik.Padding = new Padding(26, 20, 26, 14);
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 9));
        icerik.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
        govde.Controls.Add(icerik, 0, 1);

        var dilSatiri = Tablo(3, 1);
        dilSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        dilSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 60));
        dilSatiri.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        dilSatiri.Controls.Add(DilAlani("Kaynak dil", kaynak), 0, 0);
        degistir.AccessibleName = "Dilleri değiştir";
        degistir.Anchor = AnchorStyles.Bottom;
        degistir.Size = new Size(40, 34);
        degistir.Margin = new Padding(0, 0, 0, 15);
        dilSatiri.Controls.Add(degistir, 1, 0);
        dilSatiri.Controls.Add(DilAlani("Hedef dil", hedef), 2, 0);
        icerik.Controls.Add(dilSatiri, 0, 0);
        icerik.SetColumnSpan(dilSatiri, 2);

        icerik.Controls.Add(MetinAlani("Çevrilecek metin", girdi, new Padding(0, 0, 7, 0)), 0, 1);
        icerik.Controls.Add(MetinAlani("Çeviri sonucu", cikti, new Padding(7, 0, 0, 0)), 1, 1);

        var sol = Tablo(2, 1);
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142));
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        cevir.Dock = DockStyle.Fill;
        cevir.Margin = new Padding(0, 10, 0, 7);
        sol.Controls.Add(cevir, 0, 0);
        sayac.TextAlign = ContentAlignment.MiddleRight;
        sayac.Margin = new Padding(0, 0, 7, 0);
        sol.Controls.Add(sayac, 1, 0);
        icerik.Controls.Add(sol, 0, 2);

        kopyala.Anchor = AnchorStyles.Right;
        kopyala.Size = new Size(98, 40);
        icerik.Controls.Add(kopyala, 1, 2);
        ilerleme.Margin = Padding.Empty;
        icerik.Controls.Add(ilerleme, 0, 3);
        icerik.SetColumnSpan(ilerleme, 2);
        icerik.Controls.Add(durum, 0, 4);
        icerik.SetColumnSpan(durum, 2);
    }

    private async Task CevirAsync()
    {
        if (kaynak.SelectedItem is not Dil kaynakDil || hedef.SelectedItem is not Dil hedefDil)
            return;

        string? hata = CeviriServisi.GirdiyiDogrula(girdi.Text, kaynakDil, hedefDil);
        if (hata is not null)
        {
            DurumYaz(hata, Kirmizi);
            return;
        }

        cikti.Clear();
        BeklemeDurumu(true);
        DurumYaz("Çeviri yapılıyor…", Gri);
        CancellationToken iptal = kapanis.Token;
        try
        {
            cikti.Text = await servis.CevirAsync(girdi.Text, kaynakDil, hedefDil, iptal);
            DurumYaz("Çeviri tamamlandı.", Yesil);
        }
        catch (CeviriHatasi sorun)
        {
            DurumYaz(sorun.Message, Kirmizi);
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            // Form kapatılırken bekleyen istek iptal edilir.
        }
        finally
        {
            if (!IsDisposed && !Disposing)
                BeklemeDurumu(false);
        }
    }

    private void BeklemeDurumu(bool bekliyor)
    {
        cevir.Enabled = kaynak.Enabled = hedef.Enabled = degistir.Enabled = !bekliyor;
        girdi.ReadOnly = bekliyor;
        kopyala.Enabled = !bekliyor && cikti.TextLength > 0;
        ilerleme.Visible = bekliyor;
    }

    private void GirdiDegisti()
    {
        int bayt = Encoding.UTF8.GetByteCount(girdi.Text.Trim());
        sayac.Text = $"{bayt} / {CeviriServisi.BaytSiniri} bayt";
        sayac.ForeColor = bayt > CeviriServisi.BaytSiniri ? Kirmizi : Gri;
        girdi.RightToLeft = kaynak.SelectedItem is Dil { SagdanSola: true } ? RightToLeft.Yes : RightToLeft.No;
        cikti.RightToLeft = hedef.SelectedItem is Dil { SagdanSola: true } ? RightToLeft.Yes : RightToLeft.No;
        cikti.Clear();
        kopyala.Enabled = false;
        DurumYaz("MyMemory üzerinden çevrilir. İnternet bağlantısı gerekir.", Gri);
    }

    private void DilleriDegistir()
    {
        string eskiSonuc = cikti.Text;
        (kaynak.SelectedIndex, hedef.SelectedIndex) = (hedef.SelectedIndex, kaynak.SelectedIndex);
        if (eskiSonuc.Length > 0)
            girdi.Text = eskiSonuc;
        girdi.Focus();
    }

    private void SonucuKopyala()
    {
        try
        {
            Clipboard.SetText(cikti.Text);
            DurumYaz("Çeviri panoya kopyalandı.", Yesil);
        }
        catch (ExternalException)
        {
            DurumYaz("Pano şu anda kullanılamıyor. Tekrar deneyin.", Kirmizi);
        }
    }

    private void DurumYaz(string mesaj, Color renk)
    {
        durum.Text = mesaj;
        durum.ForeColor = renk;
    }

    private static TableLayoutPanel DilAlani(string baslik, ComboBox menu)
    {
        var alan = Tablo(1, 2);
        alan.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        alan.Controls.Add(Etiket(baslik, 11, Lacivert, kalin: true), 0, 0);
        alan.Controls.Add(menu, 0, 1);
        return alan;
    }

    private static TableLayoutPanel MetinAlani(string baslik, TextBox kutu, Padding kenar)
    {
        var alan = Tablo(1, 2);
        alan.Margin = kenar;
        alan.BackColor = Color.White;
        alan.Padding = new Padding(15, 8, 15, 11);
        alan.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        alan.Controls.Add(Etiket(baslik, 11, Lacivert, kalin: true), 0, 0);
        alan.Controls.Add(kutu, 0, 1);
        return alan;
    }

    private static TableLayoutPanel Tablo(int sutun, int satir) =>
        new() { ColumnCount = sutun, RowCount = satir, Dock = DockStyle.Fill, Margin = Padding.Empty };

    private static Label Etiket(string metin, float boyut, Color renk, bool kalin = false) =>
        new()
        {
            Text = metin, Dock = DockStyle.Fill, ForeColor = renk, Margin = Padding.Empty,
            Font = new Font("Segoe UI", boyut, kalin ? FontStyle.Bold : FontStyle.Regular),
            TextAlign = ContentAlignment.MiddleLeft
        };

    private static ComboBox DilMenusu(string baslik)
    {
        var menu = new ComboBox
        {
            AccessibleName = baslik, Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = Padding.Empty
        };
        menu.Items.AddRange(Diller);
        return menu;
    }

    private static TextBox MetinKutusu(string baslik, bool saltOkunur = false) => new()
    {
        AccessibleName = baslik, Dock = DockStyle.Fill, Margin = Padding.Empty, Multiline = true,
        ScrollBars = ScrollBars.Vertical, ReadOnly = saltOkunur, BackColor = Color.White,
        ForeColor = Lacivert, BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 14)
    };

    private static Button Dugme(string baslik, bool anaDugme = false) => new()
    {
        Text = baslik, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
        BackColor = anaDugme ? Yesil : Color.White, ForeColor = anaDugme ? Color.White : Lacivert,
        FlatAppearance = { BorderSize = anaDugme ? 0 : 1, BorderColor = Color.FromArgb(184, 198, 208) },
        Font = new Font("Segoe UI", 10, FontStyle.Bold), Margin = Padding.Empty
    };
}
