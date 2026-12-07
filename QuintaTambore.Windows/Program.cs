using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using System.Diagnostics;

namespace PortariaQuintaDeTambore;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class LocalData
{
    public string? AdminName { get; set; }
    public string? AdminEmail { get; set; }
    public string? PasswordSalt { get; set; }
    public string? PasswordHash { get; set; }
    public List<HouseRecord> Houses { get; set; } = [];
    public List<PersonRecord> People { get; set; } = [];
    public List<VisitRecord> Visits { get; set; } = [];
    public List<PackageRecord> Packages { get; set; } = [];
    public List<BookingRecord> Bookings { get; set; } = [];
}
public sealed class HouseRecord { public string Number { get; set; } = ""; public List<ResidentRecord> Residents { get; set; } = []; public string Responsible => Residents.FirstOrDefault(x => x.Responsible)?.Name ?? Residents.FirstOrDefault()?.Name ?? ""; }
public sealed class ResidentRecord { public string Name { get; set; } = ""; public string Cpf { get; set; } = ""; public string Phone { get; set; } = ""; public string Email { get; set; } = ""; public bool Responsible { get; set; } }
public sealed class PersonRecord { public string Name { get; set; } = ""; public string Type { get; set; } = "Visitante"; public string Document { get; set; } = ""; public string Phone { get; set; } = ""; public string Company { get; set; } = ""; public string Service { get; set; } = ""; }
public sealed class VisitRecord { public string Name { get; set; } = ""; public string Type { get; set; } = ""; public string House { get; set; } = ""; public string Decision { get; set; } = ""; public string Reason { get; set; } = ""; public string Guard { get; set; } = ""; public DateTime At { get; set; } }
public sealed class PackageRecord { public string House { get; set; }="";public string Resident { get; set; }="";public string Type { get; set; }="";public string Packaging { get; set; }="";public string Note { get; set; }="";public DateTime ReceivedAt { get; set; }=DateTime.Now;public string Status { get; set; }="Aguardando retirada";public string CollectedBy { get; set; }="";public DateTime? CollectedAt { get; set; } }
public sealed class BookingRecord { public string House { get; set; }="";public string Resident { get; set; }="";public DateTime StartsAt { get; set; }public string Status { get; set; }="Reservada";public string Attendance { get; set; }="Pendente"; }

public sealed class MainForm : Form
{
    static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuintaDeTambore");
    static readonly string DataFile = Path.Combine(DataDir, "portaria.json");
    LocalData data = new();
    string operatorName = "";
    readonly Color navy = Color.FromArgb(27, 53, 78), green = Color.FromArgb(37, 145, 99), pale = Color.FromArgb(243, 246, 249);
    readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(26), AutoScroll = true, BackColor = Color.FromArgb(243, 246, 249) };

    public MainForm()
    {
        Text = "Portaria · Quinta de Tamboré"; Width = 1120; Height = 760; MinimumSize = new Size(900, 620); StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10); BackColor = pale; LoadData();
        if (data.AdminEmail is null) ShowSetup(); else ShowLogin();
    }
    void LoadData() { Directory.CreateDirectory(DataDir); if (File.Exists(DataFile)) try { data = JsonSerializer.Deserialize<LocalData>(File.ReadAllText(DataFile)) ?? new(); } catch { data = new(); } }
    void Save() { Directory.CreateDirectory(DataDir); File.WriteAllText(DataFile, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true })); }
    static string Hash(string password, byte[] salt) => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(password, salt, 180000, HashAlgorithmName.SHA256, 32));
    void ShowSetup()
    {
        Controls.Clear(); var p = AuthPanel("Configuração inicial", "Crie a conta administradora do sistema.");
        var name = Field(p, "Nome", 165); var email = Field(p, "E-mail", 255); var pass = Field(p, "Senha (mínimo 10 caracteres)", 345, true);
        Button(p, "CRIAR CONTA", 36, 430, green, () => { if (name.Text.Trim().Length < 2 || !email.Text.Contains('@') || pass.Text.Length < 10) { MessageBox.Show("Informe nome, e-mail válido e senha de pelo menos 10 caracteres."); return; } var salt = RandomNumberGenerator.GetBytes(16); data.AdminName = name.Text.Trim(); data.AdminEmail = email.Text.Trim(); data.PasswordSalt = Convert.ToBase64String(salt); data.PasswordHash = Hash(pass.Text, salt); Save(); operatorName = data.AdminName; ShowShell(); });
    }
    void ShowLogin()
    {
        Controls.Clear(); var p = AuthPanel("Entrar", "Acesso ao aplicativo da portaria."); var email = Field(p, "E-mail", 160); var pass = Field(p, "Senha", 250, true);
        Button(p, "ENTRAR", 36, 330, navy, () => { try { if (email.Text.Trim().Equals(data.AdminEmail, StringComparison.OrdinalIgnoreCase) && Hash(pass.Text, Convert.FromBase64String(data.PasswordSalt!)) == data.PasswordHash) { operatorName = data.AdminName!; ShowShell(); } else MessageBox.Show("E-mail ou senha incorretos."); } catch { MessageBox.Show("Não foi possível validar a senha."); } });
    }
    Panel AuthPanel(string title, string subtitle)
    {
        var outer = new Panel { Dock = DockStyle.Fill, BackColor = pale }; Controls.Add(outer);
        var card = new Panel { Width = 450, Height = 500, BackColor = Color.White, Padding = new Padding(36), Left = (ClientSize.Width - 450) / 2, Top = (ClientSize.Height - 500) / 2, Anchor = AnchorStyles.None }; outer.Controls.Add(card);
        outer.Resize += (_, _) => card.Location = new Point((outer.ClientSize.Width - card.Width) / 2, (outer.ClientSize.Height - card.Height) / 2);
        Label(card, "Quinta de Tamboré", 36, 26, 23, navy, true); Label(card, title, 36, 82, 18, Color.FromArgb(35, 51, 68), true); Label(card, subtitle, 36, 112, 9, Color.Gray); return card;
    }
    TextBox Field(Control host, string label, int y, bool password = false) { Label(host,label,36,y,9,Color.FromArgb(66,83,101),true); var t=new TextBox{Left=36,Top=y+23,Width=370,Height=32,Font=new Font("Segoe UI",11),UseSystemPasswordChar=password};host.Controls.Add(t);return t; }
    void ShowShell()
    {
        Controls.Clear(); var header = new Panel { Dock = DockStyle.Top, Height = 66, BackColor = Color.White }; Controls.Add(content); Controls.Add(header);
        Label(header,"⌂   Quinta de Tamboré",24,18,16,navy,true); Label(header,$"●  Portaria online     {operatorName}",Width-270,23,10,green,true);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, BackColor = Color.White, Padding = new Padding(20,4,0,0), WrapContents=false }; Controls.Add(nav); nav.BringToFront();
        AddNav(nav,"Portaria",ShowGate); AddNav(nav,"Pessoas",ShowPeople); AddNav(nav,"Histórico",ShowHistory); AddNav(nav,"Encomendas",ShowPackages); AddNav(nav,"Reservas",ShowBookings); AddNav(nav,"Atualizações",async()=>await CheckUpdates()); ShowGate();
    }
    async Task CheckUpdates()
    {
        try
        {
            using var client=new HttpClient();client.DefaultRequestHeaders.UserAgent.ParseAdd("QuintaDeTambore/1.0");
            using var response=await client.GetAsync("https://api.github.com/repos/NinjaDark76/ctg-releases/releases/latest");
            if(!response.IsSuccessStatusCode){MessageBox.Show("Não foi possível consultar as atualizações. Tente novamente mais tarde.");return;}
            using var json=System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var tag=json.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v')??"0.0.0";
            var current=typeof(Program).Assembly.GetName().Version??new Version(0,1,0);
            if(Version.TryParse(tag,out var latest)&&latest<=current){MessageBox.Show("Você já está usando a versão mais recente.","Atualizações");return;}
            var asset=json.RootElement.GetProperty("assets").EnumerateArray().FirstOrDefault(x=>x.GetProperty("name").GetString()=="Instalar-Portaria-Quinta-de-Tambore.exe");
            if(asset.ValueKind==System.Text.Json.JsonValueKind.Undefined){MessageBox.Show("A nova versão foi encontrada, mas o instalador ainda está sendo preparado pelo GitHub.");return;}
            var url=asset.GetProperty("browser_download_url").GetString();
            if(MessageBox.Show($"A versão {tag} está disponível. Baixar e iniciar o instalador agora?","Atualização disponível",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;
            var updatePath=Path.Combine(Path.GetTempPath(),"Instalar-Portaria-Quinta-de-Tambore.exe");var bytes=await client.GetByteArrayAsync(url!);await File.WriteAllBytesAsync(updatePath,bytes);
            Process.Start(new ProcessStartInfo(updatePath){UseShellExecute=true});
        }
        catch(Exception ex){MessageBox.Show("Falha ao verificar atualização: "+ex.Message);}
    }
    void AddNav(Control host,string text,Action action) { var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,Width=110,Height=38,ForeColor=Color.FromArgb(83,101,120),BackColor=Color.White,Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>action();host.Controls.Add(b); }
    void ClearContent(string title,string sub) { content.Controls.Clear(); Label(content,title,0,0,24,navy,true); Label(content,sub,0,40,10,Color.Gray); }
    void ShowGate()
    {
        ClearContent("Portaria", "Identifique a pessoa e registre a decisão de entrada.");
        var card = Card(0,80, content.ClientSize.Width-70,520); content.Controls.Add(card);
        Label(card,"REGISTRAR VISITA",22,20,9,Color.Gray,true);
        var who = Drop(card,"Pessoa cadastrada",22,55,data.People.Select(x=>$"{x.Name} · {x.Type}").ToArray());
        var house = Input(card,"Casa de destino",22,135,"Digite o número da casa");
        var status=Label(card,"Morador responsável aparecerá aqui",22,210,11,Color.Gray,true);
        house.TextChanged+=(_,_)=>{var h=data.Houses.FirstOrDefault(x=>x.Number.Equals(house.Text.Trim(),StringComparison.OrdinalIgnoreCase));status.Text=h is null?(house.Text.Length==0?"Morador responsável aparecerá aqui":"Casa não encontrada"):$"Responsável: {h.Responsible}";status.ForeColor=h is null?Color.Firebrick:green;};
        var reason=Input(card,"Motivo (opcional)",22,255,"Observação");
        Button(card,"LIBERAR",22,330,green,()=>SaveVisit(who.SelectedItem?.ToString(),house.Text,reason.Text,true)); Button(card,"NEGAR",190,330,Color.FromArgb(187,75,68),()=>SaveVisit(who.SelectedItem?.ToString(),house.Text,reason.Text,false));
        Label(card,"Câmera / reconhecimento facial ainda não conectado — identificação manual",22,410,9,Color.Gray);
    }
    void SaveVisit(string? selected,string house,string reason,bool allow)
    {
        var person=data.People.FirstOrDefault(p=>selected?.StartsWith(p.Name+" ·",StringComparison.Ordinal)==true); if(person is null){MessageBox.Show("Cadastre e selecione uma pessoa primeiro.");return;}
        var h=data.Houses.FirstOrDefault(x=>x.Number.Equals(house.Trim(),StringComparison.OrdinalIgnoreCase)); if(allow&&h is null){MessageBox.Show("Informe uma casa cadastrada para liberar.");return;}
        data.Visits.Insert(0,new VisitRecord{Name=person.Name,Type=person.Type,House=house.Trim(),Decision=allow?"Liberado":"Negado",Reason=reason.Trim(),Guard=operatorName,At=DateTime.Now});Save();MessageBox.Show(allow?"Entrada liberada e registrada.":"Negativa registrada.");ShowGate();
    }
    void ShowPeople()
    {
        ClearContent("Pessoas e casas", "Cadastre casas, moradores, visitantes e prestadores.");
        var hcard=Card(0,80,355,220);content.Controls.Add(hcard);Label(hcard,"Cadastrar casa",18,16,14,navy,true);var hn=Input(hcard,"Número da casa",18,55,"Ex.: 12");Button(hcard,"ADICIONAR CASA",18,120,navy,()=>{if(string.IsNullOrWhiteSpace(hn.Text)||data.Houses.Any(x=>x.Number==hn.Text.Trim())){MessageBox.Show("Número inválido ou já cadastrado.");return;}data.Houses.Add(new HouseRecord{Number=hn.Text.Trim()});Save();ShowPeople();});
        var pcard=Card(385,80,390,470);content.Controls.Add(pcard);Label(pcard,"Visitante ou prestador",18,16,14,navy,true);var pn=Input(pcard,"Nome completo",18,55,"Nome");var type=Drop(pcard,"Tipo",18,125,new[]{"Visitante","Prestador de serviço"});var doc=Input(pcard,"Documento",18,195,"CPF ou documento");var phone=Input(pcard,"Telefone",18,265,"Telefone");var company=Input(pcard,"Empresa",18,335,"Preencha se prestador");var service=Input(pcard,"Tipo de serviço",18,405,"Serviço");Button(pcard,"CADASTRAR PESSOA",18,455,green,()=>{if(string.IsNullOrWhiteSpace(pn.Text)){MessageBox.Show("Informe o nome.");return;}data.People.Add(new PersonRecord{Name=pn.Text.Trim(),Type=type.SelectedItem?.ToString()??"Visitante",Document=doc.Text.Trim(),Phone=phone.Text.Trim(),Company=company.Text.Trim(),Service=service.Text.Trim()});Save();ShowPeople();});
        var rcard=Card(0,320,355,430);content.Controls.Add(rcard);Label(rcard,"Cadastrar morador",18,16,14,navy,true);var rn=Input(rcard,"Nome completo",18,55,"Nome");var rh=Drop(rcard,"Casa",18,125,data.Houses.Select(x=>x.Number).ToArray());var rcpf=Input(rcard,"CPF",18,195,"CPF");var rphone=Input(rcard,"Telefone / WhatsApp",18,265,"Telefone");var remail=Input(rcard,"E-mail",18,335,"E-mail");var resp=new CheckBox{Text="Responsável da casa",Left=18,Top=380,AutoSize=true};rcard.Controls.Add(resp);Button(rcard,"CADASTRAR MORADOR",18,398,green,()=>{var house=data.Houses.FirstOrDefault(x=>x.Number==rh.SelectedItem?.ToString());if(house is null||string.IsNullOrWhiteSpace(rn.Text)){MessageBox.Show("Cadastre uma casa e informe o nome do morador.");return;}if(resp.Checked)foreach(var old in house.Residents)old.Responsible=false;house.Residents.Add(new ResidentRecord{Name=rn.Text.Trim(),Cpf=rcpf.Text.Trim(),Phone=rphone.Text.Trim(),Email=remail.Text.Trim(),Responsible=resp.Checked||house.Residents.Count==0});Save();ShowPeople();});
        var list=Card(0,780,775,400);content.Controls.Add(list);Label(list,"Casas e moradores",18,15,12,navy,true);var y=48;foreach(var h in data.Houses){Label(list,$"Casa {h.Number} · Responsável: {h.Responsible}",18,y,10,navy,true);y+=25;foreach(var r in h.Residents){Label(list,$"    {r.Name} {(r.Responsible?"· Responsável":"")} · {r.Phone}",28,y,9,Color.DimGray);y+=21;}}y+=10;Label(list,"Visitantes e prestadores cadastrados",18,y,12,navy,true);y+=32;foreach(var person in data.People){Label(list,$"{person.Name} · {person.Type} · {person.Document}",18,y,9,Color.DimGray);y+=22;}
    }
    void ShowHistory()
    {
        ClearContent("Histórico", "Registros de acesso mais recentes. Pesquise por nome, casa, tipo ou decisão e exporte os resultados em CSV.");var card=Card(0,80,content.ClientSize.Width-70,content.ClientSize.Height-100);card.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;content.Controls.Add(card);
        var search=new TextBox{Left=16,Top=16,Width=340,Height=34,PlaceholderText="Buscar nome, casa ou decisão",Font=new Font("Segoe UI",10)};card.Controls.Add(search);
        var export=new Button{Text="EXPORTAR CSV",Left=370,Top=14,Width=140,Height=36,BackColor=navy,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};export.FlatAppearance.BorderSize=0;card.Controls.Add(export);
        var grid=new DataGridView{Left=16,Top=62,Width=card.Width-32,Height=card.Height-78,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AutoGenerateColumns=true,AllowUserToAddRows=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};card.Controls.Add(grid);
        void RefreshRows(){var q=search.Text.Trim();grid.DataSource=data.Visits.Where(x=>q.Length==0||$"{x.Name} {x.Type} {x.House} {x.Decision} {x.Guard}".Contains(q,StringComparison.OrdinalIgnoreCase)).Select(x=>new{Data=x.At.ToString("dd/MM/yyyy HH:mm"),x.Name,x.Type,x.House,x.Decision,x.Reason,Porteiro=x.Guard}).ToList();}
        search.TextChanged+=(_,_)=>RefreshRows();RefreshRows();
        export.Click+=(_,_)=>{using var dialog=new SaveFileDialog{Filter="Arquivo CSV (*.csv)|*.csv",FileName=$"historico-portaria-{DateTime.Now:yyyyMMdd}.csv"};if(dialog.ShowDialog(this)!=DialogResult.OK)return;var q=search.Text.Trim();var rows=data.Visits.Where(x=>q.Length==0||$"{x.Name} {x.Type} {x.House} {x.Decision} {x.Guard}".Contains(q,StringComparison.OrdinalIgnoreCase));var sb=new StringBuilder("Data;Pessoa;Tipo;Casa;Decisao;Motivo;Porteiro\r\n");foreach(var r in rows)sb.AppendLine(string.Join(';',new[]{r.At.ToString("dd/MM/yyyy HH:mm"),r.Name,r.Type,r.House,r.Decision,r.Reason,r.Guard}.Select(EscapeCsv)));File.WriteAllText(dialog.FileName,"\uFEFF"+sb.ToString(),Encoding.UTF8);MessageBox.Show("Arquivo CSV exportado.");};
    }
    static string EscapeCsv(string value)=>"\""+(value??"").Replace("\"","\"\"")+"\"";
    void ShowPackages()
    {
        ClearContent("Encomendas e correspondência", "Registre entregas e acompanhe retiradas por casa.");
        var form=Card(0,80,365,450);content.Controls.Add(form);Label(form,"Cadastrar encomenda",18,16,14,navy,true);
        var house=Drop(form,"Casa",18,55,data.Houses.Select(x=>x.Number).ToArray());var kind=Input(form,"Tipo da encomenda",18,125,"Caixa, envelope...");var package=Input(form,"Embalagem",18,195,"Caixa, envelope, saco...");var note=Input(form,"Observação",18,265,"Ex.: recebido na portaria");
        Button(form,"SALVAR ENCOMENDA",18,335,green,()=>{var h=data.Houses.FirstOrDefault(x=>x.Number==house.SelectedItem?.ToString());if(h is null){MessageBox.Show("Cadastre uma casa antes.");return;}data.Packages.Insert(0,new PackageRecord{House=h.Number,Resident=h.Responsible,Type=kind.Text.Trim(),Packaging=package.Text.Trim(),Note=note.Text.Trim()});Save();MessageBox.Show("Encomenda registrada.");ShowPackages();});
        var list=Card(385,80,content.ClientSize.Width-430,530);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Pendentes de retirada",18,16,14,navy,true);
        var grid=new DataGridView{Left=16,Top=52,Width=list.Width-32,Height=list.Height-116,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,DataSource=data.Packages.Where(x=>x.Status=="Aguardando retirada").Select(x=>new{Casa=x.House,Morador=x.Resident,Tipo=x.Type,Embalagem=x.Packaging,Recebido=x.ReceivedAt.ToString("dd/MM HH:mm"),x.Note}).ToList()};list.Controls.Add(grid);
        Button(list,"REGISTRAR RETIRADA",16,list.Height-50,navy,()=>{if(grid.CurrentRow is null){MessageBox.Show("Selecione uma encomenda pendente.");return;}var houseNo=grid.CurrentRow.Cells["Casa"].Value?.ToString();var record=data.Packages.FirstOrDefault(x=>x.House==houseNo&&x.Status=="Aguardando retirada");if(record is null)return;var name=Prompt("Quem retirou a encomenda?","Retirada");if(string.IsNullOrWhiteSpace(name))return;record.Status="Retirada";record.CollectedBy=name;record.CollectedAt=DateTime.Now;Save();ShowPackages();});
        var hist=Card(0,555,content.ClientSize.Width-45,350);hist.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(hist);Label(hist,"Histórico de encomendas",18,16,13,navy,true);var y=52;foreach(var p in data.Packages.Take(12)){Label(hist,$"Casa {p.House} · {p.Type} · {p.Status} · {p.ReceivedAt:dd/MM HH:mm} {(p.CollectedBy.Length>0?"· retirado por "+p.CollectedBy:"")}",18,y,9,Color.DimGray);y+=22;}
    }
    void ShowBookings()
    {
        ClearContent("Reservas da quadra", "Agendamento local com verificação de conflito de horário.");
        var form=Card(0,80,365,390);content.Controls.Add(form);Label(form,"Nova reserva",18,16,14,navy,true);var house=Drop(form,"Casa",18,55,data.Houses.Select(x=>x.Number).ToArray());var day=new DateTimePicker{Left=18,Top=147,Width=300,Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",MinDate=DateTime.Today,ShowUpDown=true};Label(form,"Data e hora",18,115,9,Color.FromArgb(66,83,101),true);form.Controls.Add(day);
        Button(form,"RESERVAR 1 HORA",18,210,green,()=>{var h=data.Houses.FirstOrDefault(x=>x.Number==house.SelectedItem?.ToString());var start=day.Value;if(h is null){MessageBox.Show("Cadastre uma casa antes.");return;}if(start<DateTime.Now.AddMinutes(10)){MessageBox.Show("A reserva deve começar pelo menos em 10 minutos.");return;}if(data.Bookings.Any(x=>x.Status=="Reservada"&&x.StartsAt<start.AddHours(1)&&x.StartsAt.AddHours(1)>start)){MessageBox.Show("Esse horário já está reservado.");return;}var weekStart=DateTime.Today.AddDays(-(int)DateTime.Today.DayOfWeek);if(data.Bookings.Count(x=>x.House==h.Number&&x.Status=="Reservada"&&x.StartsAt>=weekStart&&x.StartsAt<weekStart.AddDays(7))>=2){MessageBox.Show("Limite de duas reservas por casa nesta semana.");return;}data.Bookings.Add(new BookingRecord{House=h.Number,Resident=h.Responsible,StartsAt=start});Save();ShowBookings();});
        var list=Card(385,80,content.ClientSize.Width-430,650);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Agenda da quadra",18,16,14,navy,true);var y=56;foreach(var b in data.Bookings.Where(x=>x.Status=="Reservada").OrderBy(x=>x.StartsAt)){Label(list,$"{b.StartsAt:ddd, dd/MM · HH:mm}–{b.StartsAt.AddHours(1):HH:mm}   Casa {b.House} · {b.Resident} · {b.Attendance}",18,y,9,Color.DimGray);y+=28;}if(y==56)Label(list,"Nenhuma reserva cadastrada.",18,y,9,Color.Gray);
        Button(list,"CANCELAR PRÓXIMA RESERVA",18,list.Height-55,Color.FromArgb(187,75,68),()=>{var upcoming=data.Bookings.Where(x=>x.Status=="Reservada"&&x.StartsAt>=DateTime.Now).OrderBy(x=>x.StartsAt).FirstOrDefault();if(upcoming is null){MessageBox.Show("Não há reserva futura.");return;}if(upcoming.StartsAt<DateTime.Now.AddHours(2)){MessageBox.Show("Cancelamento permitido até 2 horas antes.");return;}upcoming.Status="Cancelada";Save();ShowBookings();});
    }
    static string? Prompt(string text,string title){using var form=new Form{Text=title,Width=380,Height=170,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog};var label=new Label{Text=text,Left=16,Top=18,AutoSize=true};var input=new TextBox{Left=16,Top=48,Width=330};var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=260,Top=88,Width=86};form.Controls.AddRange([label,input,ok]);form.AcceptButton=ok;return form.ShowDialog()==DialogResult.OK?input.Text:null;}
    Panel Card(int x,int y,int w,int h)=>new(){Left=x,Top=y,Width=w,Height=h,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Anchor=AnchorStyles.Top|AnchorStyles.Left};
    Label Label(Control host,string text,int x,int y,int size,Color color,bool bold=false){var label=new Label{Text=text,Left=x,Top=y,AutoSize=true,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color};host.Controls.Add(label);return label;}
    TextBox Input(Control host,string label,int x,int y,string placeholder){Label(host,label,x,y,9,Color.FromArgb(66,83,101),true);var t=new TextBox{Left=x,Top=y+22,Width=Math.Min(360,host.Width-x-38),Height=29,Text=placeholder=="Nome"?"": "",Font=new Font("Segoe UI",10)};host.Controls.Add(t);return t;}
    ComboBox Drop(Control host,string label,int x,int y,string[] values){Label(host,label,x,y,9,Color.FromArgb(66,83,101),true);var c=new ComboBox{Left=x,Top=y+22,Width=Math.Min(360,host.Width-x-38),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",10)};c.Items.AddRange(values);if(c.Items.Count>0)c.SelectedIndex=0;host.Controls.Add(c);return c;}
    void Button(Control host,string text,int x,int y,Color color,Action action){var b=new Button{Text=text,Left=x,Top=y,Width=150,Height=42,BackColor=color,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold),Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>action();host.Controls.Add(b);}
}

