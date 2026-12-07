using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using System.Net.Http;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Net;
using System.Net.Mail;
using Cv2 = OpenCvSharp.Cv2;
using Mat = OpenCvSharp.Mat;
using VideoCapture = OpenCvSharp.VideoCapture;
using VideoCaptureAPIs = OpenCvSharp.VideoCaptureAPIs;
using VideoCaptureProperties = OpenCvSharp.VideoCaptureProperties;

namespace PortariaQuintaDeTambore;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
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
    public List<UserAccount> Users {get;set;}=[];
    public List<HouseRecord> Houses { get; set; } = [];
    public List<PersonRecord> People { get; set; } = [];
    public List<VisitRecord> Visits { get; set; } = [];
    public List<PackageRecord> Packages { get; set; } = [];
    public List<BookingRecord> Bookings { get; set; } = [];
    public List<AuditRecord> Audit { get; set; } = [];
    public List<AuthorizationRecord> Authorizations { get; set; } = [];
    public MailConfig Mail { get; set; } = new();
    public List<NotificationRecord> Notifications { get; set; } = [];
    public AppConfig Config {get;set;}=new();
}
public sealed class HouseRecord { public string Number { get; set; } = ""; public List<ResidentRecord> Residents { get; set; } = []; public string Responsible => Residents.FirstOrDefault(x => x.Responsible)?.Name ?? Residents.FirstOrDefault()?.Name ?? ""; }
public sealed class ResidentRecord { public string Name { get; set; } = ""; public string Cpf { get; set; } = ""; public string Phone { get; set; } = ""; public string Email { get; set; } = ""; public string PhotoPath{get;set;}="";public bool Responsible { get; set; }public DateTime? ConsentAt{get;set;} }
public sealed class PersonRecord { public string Name { get; set; } = ""; public string Type { get; set; } = "Visitante"; public string DocumentType { get; set; } = "RG"; public string Document { get; set; } = ""; public string Phone { get; set; } = ""; public string Company { get; set; } = ""; public string Service { get; set; } = ""; public string PhotoPath { get; set; } = ""; public bool Blocked { get; set; }public DateTime? ConsentAt{get;set;} }
public sealed class VisitRecord { public string Name { get; set; } = ""; public string Type { get; set; } = ""; public string House { get; set; } = ""; public string Decision { get; set; } = ""; public string Reason { get; set; } = ""; public string Guard { get; set; } = ""; public DateTime At { get; set; } }
public sealed class PackageRecord { public string Id{get;set;}=Guid.NewGuid().ToString("N");public string House { get; set; }="";public string Resident { get; set; }="";public string Type { get; set; }="";public string Packaging { get; set; }="";public string Weight{get;set;}="";public string Height{get;set;}="";public string Width{get;set;}="";public string Depth{get;set;}="";public string PhotoPath{get;set;}="";public string Note { get; set; }="";public DateTime ReceivedAt { get; set; }=DateTime.Now;public string Status { get; set; }="Aguardando retirada";public string CollectedBy { get; set; }="";public DateTime? CollectedAt { get; set; }public DateTime? LastReminderAt{get;set;} }
public sealed class BookingRecord { public string Id{get;set;}=Guid.NewGuid().ToString("N");public string House { get; set; }="";public string Resident { get; set; }="";public DateTime StartsAt { get; set; }public string Status { get; set; }="Reservada";public string Attendance { get; set; }="Pendente"; }
public sealed class AuditRecord { public DateTime At {get;set;}=DateTime.Now; public string Actor {get;set;}=""; public string Action {get;set;}=""; }
public sealed class UserAccount {public string Name{get;set;}="";public string Email{get;set;}="";public string Role{get;set;}="Porteiro";public string House{get;set;}="";public string Salt{get;set;}="";public string Hash{get;set;}="";public bool Active{get;set;}=true;}
public sealed class AuthorizationRecord {public string VisitorName {get;set;}="";public string House {get;set;}="";public string Resident {get;set;}="";public DateTime ValidUntil {get;set;}public bool Recurring {get;set;}public string Notes {get;set;}="";public bool Active {get;set;}=true;}
public sealed class MailConfig {public string Host{get;set;}="";public int Port{get;set;}=587;public string User{get;set;}="";public string EncryptedPassword{get;set;}="";public string From{get;set;}="";public bool UseTls{get;set;}=true;}
public sealed class NotificationRecord {public DateTime At{get;set;}=DateTime.Now;public string Channel{get;set;}="";public string Recipient{get;set;}="";public string Result{get;set;}="";public string Details{get;set;}="";}
public sealed class AppConfig {public int WeeklyReservationLimit{get;set;}=2;public int ReservationDurationMinutes{get;set;}=60;public int MaxAdvanceDays{get;set;}=30;public int CancellationDeadlineHours{get;set;}=2;public string CourtOpens{get;set;}="07:00";public string CourtCloses{get;set;}="22:00";public int PackageReminderDays{get;set;}=0;}

public sealed class MainForm : Form
{
    static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "QuintaDeTambore");
    static readonly string DataFile = Path.Combine(DataDir, "portaria.json");
    LocalData data = new();
    string operatorName = "";
    string operatorRole="Administrador";
    string operatorHouse="";
    string operatorEmail="";
    string pendingGatePhotoPath="";
    Action? contentLayout;
    readonly Color navy = Color.FromArgb(27, 53, 78), green = Color.FromArgb(37, 145, 99), pale = Color.FromArgb(243, 246, 249);
    readonly Panel content = new() { Dock = DockStyle.Fill, Padding = new Padding(26), AutoScroll = true, BackColor = Color.FromArgb(243, 246, 249) };

    public MainForm()
    {
        Text = "Portaria · Quinta de Tamboré"; Width = 1120; Height = 760; MinimumSize = new Size(900, 620); StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10); BackColor = pale; LoadData();content.Resize+=(_,_)=>contentLayout?.Invoke();
        if (data.AdminEmail is null) ShowSetup(); else ShowLogin();
    }
    void LoadData() { Directory.CreateDirectory(DataDir); if (File.Exists(DataFile)) try { var stored=File.ReadAllText(DataFile);var json=stored.StartsWith("QTB1:")?Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(stored[5..]),null,DataProtectionScope.CurrentUser)):stored;data=JsonSerializer.Deserialize<LocalData>(json)??new(); } catch(Exception ex) { MessageBox.Show("Não foi possível abrir o arquivo protegido de dados. Ele pode ter sido copiado de outra conta Windows ou estar danificado. O app será fechado sem alterar o arquivo.\n\n"+ex.Message,"Dados locais",MessageBoxButtons.OK,MessageBoxIcon.Error);Environment.Exit(1); } }
    void Save(string action="Dados atualizados") { if(!string.IsNullOrWhiteSpace(operatorName))data.Audit.Insert(0,new AuditRecord{At=DateTime.Now,Actor=operatorName,Action=action});Persist(); }
    void AuditAccess(string action){if(string.IsNullOrWhiteSpace(operatorName))return;data.Audit.Insert(0,new AuditRecord{At=DateTime.Now,Actor=operatorName,Action=action});Persist();}
    void Persist(){Directory.CreateDirectory(DataDir);if(data.Audit.Count>10000)data.Audit=data.Audit.Take(10000).ToList();var json=JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true});var encrypted=ProtectedData.Protect(Encoding.UTF8.GetBytes(json),null,DataProtectionScope.CurrentUser);var temp=DataFile+".tmp";File.WriteAllText(temp,"QTB1:"+Convert.ToBase64String(encrypted));File.Move(temp,DataFile,true);}
    static string Hash(string password, byte[] salt) => Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(password, salt, 180000, HashAlgorithmName.SHA256, 32));
    void ShowSetup()
    {
        Controls.Clear(); var p = AuthPanel("Configuração inicial", "Crie a conta administradora do sistema.");
        var name = Field(p, "Nome", 165); var email = Field(p, "E-mail", 255); var pass = Field(p, "Senha (mínimo 10 caracteres)", 345, true);
        Button(p, "CRIAR CONTA", 36, 430, green, () => { if (name.Text.Trim().Length < 2 || !email.Text.Contains('@') || pass.Text.Length < 10) { MessageBox.Show("Informe nome, e-mail válido e senha de pelo menos 10 caracteres."); return; } var salt = RandomNumberGenerator.GetBytes(16); data.AdminName = name.Text.Trim(); data.AdminEmail = email.Text.Trim(); data.PasswordSalt = Convert.ToBase64String(salt); data.PasswordHash = Hash(pass.Text, salt);data.Users.Add(new UserAccount{Name=data.AdminName,Email=data.AdminEmail,Role="Administrador",Salt=data.PasswordSalt,Hash=data.PasswordHash});operatorName=data.AdminName;operatorRole="Administrador";operatorEmail=data.AdminEmail;Save("Conta administradora criada");ShowShell(); });
    }
    void ShowLogin()
    {
        Controls.Clear(); var p = AuthPanel("Entrar", "Acesso ao aplicativo da portaria."); var email = Field(p, "E-mail", 160); var pass = Field(p, "Senha", 250, true);
        Button(p, "ENTRAR", 36, 330, navy, () => { try {var account=data.Users.FirstOrDefault(u=>u.Active&&u.Email.Equals(email.Text.Trim(),StringComparison.OrdinalIgnoreCase));if(account is not null&&Hash(pass.Text,Convert.FromBase64String(account.Salt))==account.Hash){operatorName=account.Name;operatorEmail=account.Email;operatorRole=account.Role;operatorHouse=account.House;AuditAccess("Login");ShowShell();}else if(email.Text.Trim().Equals(data.AdminEmail,StringComparison.OrdinalIgnoreCase)&&Hash(pass.Text,Convert.FromBase64String(data.PasswordSalt!))==data.PasswordHash){operatorName=data.AdminName!;operatorEmail=data.AdminEmail!;operatorRole="Administrador";AuditAccess("Login");ShowShell();}else MessageBox.Show("E-mail ou senha incorretos.");}catch{MessageBox.Show("Não foi possível validar a senha.");} });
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
        Label(header,"⌂   Quinta de Tamboré",24,18,16,navy,true); Label(header,$"●  {operatorName} · {operatorRole}",Width-340,23,10,green,true);var logout=new Button{Text="Sair",Left=Width-95,Top=14,Width=65,Height=36,Anchor=AnchorStyles.Top|AnchorStyles.Right,FlatStyle=FlatStyle.Flat,ForeColor=Color.FromArgb(83,101,120)};logout.Click+=(_,_)=>{operatorName="";operatorRole="";operatorHouse="";operatorEmail="";ShowLogin();};header.Controls.Add(logout);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 84, BackColor = Color.White, Padding = new Padding(18,6,14,4), WrapContents=true, AutoScroll=true }; Controls.Add(nav); nav.BringToFront();
        if(operatorRole=="Morador"){AddNav(nav,"Início",ShowResidentHome);AddNav(nav,"Autorizar visitante",ShowResidentAuthorization);AddNav(nav,"Reservar quadra",ShowBookings);AddNav(nav,"Minhas encomendas",ShowPackages);ShowResidentHome();return;}
        AddNav(nav,"Portaria",ShowGate); AddNav(nav,"Pessoas",ShowPeople); AddNav(nav,"Autorizações",ShowAuthorizations); AddNav(nav,"Histórico",ShowHistory);if(operatorRole=="Administrador")AddNav(nav,"Auditoria",ShowAudit);AddNav(nav,"Encomendas",ShowPackages); AddNav(nav,"Reservas",ShowBookings); if(operatorRole=="Administrador"){AddNav(nav,"Configuração",ShowSettings);AddNav(nav,"Usuários",ShowUsers);}AddNav(nav,"Atualizações",async()=>await CheckUpdates()); ShowGate();
    }
    async Task CheckUpdates()
    {
        try
        {
            using var client=new HttpClient{Timeout=TimeSpan.FromMinutes(30)};client.DefaultRequestHeaders.UserAgent.ParseAdd("QuintaDeTambore/1.0");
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
            if(string.IsNullOrWhiteSpace(url)){MessageBox.Show("O GitHub não informou o endereço do instalador.","Atualização",MessageBoxButtons.OK,MessageBoxIcon.Error);return;}
            var updatePath=Path.Combine(Path.GetTempPath(),$"Instalar-Portaria-Quinta-de-Tambore-{tag}.exe");
            using var progress=new UpdateProgressForm();progress.Show(this);progress.Refresh();
            try
            {
                using var downloadResponse=await client.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,progress.Cancellation.Token);downloadResponse.EnsureSuccessStatusCode();
                var expected=downloadResponse.Content.Headers.ContentLength;await using var input=await downloadResponse.Content.ReadAsStreamAsync(progress.Cancellation.Token);await using var output=new FileStream(updatePath,FileMode.Create,FileAccess.Write,FileShare.None,81920,true);var buffer=new byte[81920];long received=0;int count;
                while((count=await input.ReadAsync(buffer,progress.Cancellation.Token))>0){await output.WriteAsync(buffer.AsMemory(0,count),progress.Cancellation.Token);received+=count;progress.SetProgress(received,expected);}
                await output.FlushAsync(progress.Cancellation.Token);
                if(received<1||(expected.HasValue&&received!=expected.Value))throw new IOException("O download terminou incompleto. Tente novamente.");
            }
            catch(OperationCanceledException){if(File.Exists(updatePath))File.Delete(updatePath);progress.Close();MessageBox.Show("Download cancelado.","Atualização",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
            catch{if(File.Exists(updatePath))File.Delete(updatePath);throw;}
            progress.Close();
            var started=Process.Start(new ProcessStartInfo{FileName=updatePath,UseShellExecute=true,Verb="open",WorkingDirectory=Path.GetTempPath()});
            if(started is null)throw new InvalidOperationException("O Windows não iniciou o instalador. Baixe-o manualmente na página de Releases do GitHub.");
            MessageBox.Show("Download concluído. O instalador foi aberto. Siga as instruções na janela dele para concluir a atualização.","Atualização",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex){MessageBox.Show("Não foi possível concluir a atualização. Confira sua conexão e tente novamente.\n\nDetalhes: "+ex.Message,"Atualização",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
    void AddNav(Control host,string text,Action action) { var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,Width=104,Height=38,ForeColor=Color.FromArgb(83,101,120),BackColor=Color.White,Cursor=Cursors.Hand,Margin=new Padding(3,2,3,2)};b.FlatAppearance.BorderSize=0;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(236,243,248);b.Click+=(_,_)=>action();host.Controls.Add(b); }
    void ClearContent(string title,string sub) { contentLayout=null;content.Controls.Clear();Label(content,title,0,0,24,navy,true);Label(content,sub,0,40,10,Color.Gray); }
    void ShowGate()
    {
        ClearContent("Portaria", "Identifique a pessoa e registre a decisão de entrada.");
        var total=Math.Max(780,content.ClientSize.Width-60);var leftWidth=(int)(total*.57);var rightWidth=total-leftWidth-18;
        var camera=Card(0,80,leftWidth,540);content.Controls.Add(camera);Label(camera,"IDENTIFICAÇÃO",18,18,9,Color.Gray,true);Label(camera,"Imagem de referência do cadastro",18,42,12,navy,true);
        var picture=new PictureBox{Left=18,Top=76,Width=leftWidth-36,Height=360,BorderStyle=BorderStyle.FixedSingle,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(237,241,245)};camera.Controls.Add(picture);
        var camHint=Label(camera,"Selecione uma pessoa cadastrada para ver a foto.",18,447,9,Color.Gray);
        var card=Card(leftWidth+18,80,rightWidth,540);card.Anchor=AnchorStyles.Top|AnchorStyles.Left;content.Controls.Add(card);Label(card,"REGISTRAR VISITA",18,18,9,Color.Gray,true);
        var who=Drop(card,"Pessoa cadastrada",18,48,GateOptions());
        var newPerson=new Button{Text="Cadastrar pessoa não encontrada",Left=18,Top=103,Width=Math.Max(200,rightWidth-36),Height=30,FlatStyle=FlatStyle.Flat,ForeColor=navy};newPerson.Click+=(_,_)=>ShowPeople();card.Controls.Add(newPerson);
        var visitInfo=Label(card,"Última visita: —",18,141,8,Color.Gray);
        var house=Input(card,"Casa de destino",18,175,"Digite o número da casa");
        var status=Label(card,"Morador responsável aparecerá aqui",18,247,9,Color.Gray,true);
        var reason=Input(card,"Motivo (opcional)",18,285,"Observação");
        void RefreshVisitorInfo(){var selected=who.SelectedItem?.ToString();var person=data.People.FirstOrDefault(p=>selected?.StartsWith(p.Name+" ·",StringComparison.Ordinal)==true);var resident=FindResidentOption(selected);picture.Image=person is not null?ReadProtectedPhoto(person.PhotoPath):resident.HasValue?ReadProtectedPhoto(resident.Value.Resident.PhotoPath):null;camHint.Text=person is not null?$"{person.Name} · {(person.Blocked?"BLOQUEADO":"Cadastro ativo")}":resident.HasValue?$"Morador · Casa {resident.Value.House.Number}":"Selecione uma pessoa cadastrada para ver a foto.";var displayName=person?.Name??(resident.HasValue?resident.Value.Resident.Name:null);var recent=displayName is null?null:data.Visits.Where(v=>v.Name==displayName&&v.Decision=="Liberado").OrderByDescending(v=>v.At).FirstOrDefault();visitInfo.Text=recent is null?"Última visita: nenhuma":$"Última visita: {recent.At:dd/MM/yyyy HH:mm} · Casa {recent.House}";if(resident.HasValue){house.Text=resident.Value.House.Number;house.Enabled=false;}else house.Enabled=true;}
        who.SelectedIndexChanged+=(_,_)=>RefreshVisitorInfo();
        Button(camera,"ABRIR CÂMERA E CAPTURAR FOTO",18,475,navy,()=>{var selected=who.SelectedItem?.ToString();var person=data.People.FirstOrDefault(p=>selected?.StartsWith(p.Name+" ·",StringComparison.Ordinal)==true);var resident=FindResidentOption(selected);using var cam=new CameraCaptureForm();if(cam.ShowDialog(this)==DialogResult.OK&&cam.SavedPath is not null){var encrypted=ProtectPhoto(cam.SavedPath);picture.Image=ReadProtectedPhoto(encrypted);if(person is not null){person.PhotoPath=encrypted;Save("Foto de referência atualizada");camHint.Text=$"Foto atualizada para {person.Name}.";}else if(resident.HasValue){resident.Value.Resident.PhotoPath=encrypted;Save("Foto de referência atualizada");camHint.Text=$"Foto atualizada para {resident.Value.Resident.Name}.";}else{pendingGatePhotoPath=encrypted;camHint.Text="Foto capturada. Clique em ‘Cadastrar pessoa não encontrada’ para completar o cadastro.";}}});
        house.TextChanged+=(_,_)=>{var h=data.Houses.FirstOrDefault(x=>x.Number.Equals(house.Text.Trim(),StringComparison.OrdinalIgnoreCase));status.Text=h is null?(house.Text.Length==0?"Morador responsável aparecerá aqui":"Casa não encontrada"):$"Morador responsável: {h.Responsible}";status.ForeColor=h is null?Color.Firebrick:green;if(h is not null){var selected=who.SelectedItem?.ToString();var person=data.People.FirstOrDefault(p=>selected?.StartsWith(p.Name+" ·",StringComparison.Ordinal)==true);var auth=person is null?null:ActiveAuthorization(person.Name,h.Number);if(auth is not null)status.Text+=$" · autorizado por {auth.Resident}";}};
        Button(card,"LIBERAR",18,377,green,()=>SaveVisit(who.SelectedItem?.ToString(),house.Text,reason.Text,true));Button(card,"NEGAR",190,377,Color.FromArgb(187,75,68),()=>SaveVisit(who.SelectedItem?.ToString(),house.Text,reason.Text,false));
        Label(card,"Entrada é registrada manualmente após confirmação do porteiro.",18,435,8,Color.Gray);
        contentLayout=()=>{var width=Math.Max(780,content.ClientSize.Width-60);var lw=(int)(width*.57);var rw=width-lw-18;camera.SetBounds(0,80,lw,540);card.SetBounds(lw+18,80,rw,540);picture.Width=Math.Max(220,lw-36);who.Width=Math.Max(190,rw-36);newPerson.Width=Math.Max(190,rw-36);house.Width=Math.Max(190,rw-36);reason.Width=Math.Max(190,rw-36);};contentLayout();
    }
    void SaveVisit(string? selected,string house,string reason,bool allow)
    {
        var person=data.People.FirstOrDefault(p=>selected?.StartsWith(p.Name+" ·",StringComparison.Ordinal)==true);var residentOption=FindResidentOption(selected); if(person is null&&!residentOption.HasValue){MessageBox.Show("Cadastre e selecione uma pessoa primeiro.");return;}
        if(person is not null&&person.Blocked&&allow){MessageBox.Show("Este visitante está bloqueado. A entrada não pode ser liberada.");return;}
        var h=residentOption?.House??data.Houses.FirstOrDefault(x=>x.Number.Equals(house.Trim(),StringComparison.OrdinalIgnoreCase)); if(allow&&h is null){MessageBox.Show("Informe uma casa cadastrada para liberar.");return;}
        var auth=h is null||person is null?null:ActiveAuthorization(person.Name,h.Number);var finalReason=string.IsNullOrWhiteSpace(reason)&&auth is not null?$"Autorizado por {auth.Resident}":reason.Trim();var name=person?.Name??residentOption!.Value.Resident.Name;var type=person?.Type??"Morador";
        data.Visits.Insert(0,new VisitRecord{Name=name,Type=type,House=h?.Number??house.Trim(),Decision=allow?"Liberado":"Negado",Reason=finalReason,Guard=operatorName,At=DateTime.Now});Save(allow?"Acesso liberado":"Acesso negado");MessageBox.Show(allow?"Entrada liberada e registrada.":"Negativa registrada.");ShowGate();
    }
    string[] GateOptions()=>data.People.Select(x=>$"{x.Name} · {x.Type}").Concat(data.Houses.SelectMany(h=>h.Residents.Select(r=>$"{r.Name} · Morador · Casa {h.Number}"))).ToArray();
    (HouseRecord House,ResidentRecord Resident)? FindResidentOption(string? selected){if(selected is null)return null;foreach(var house in data.Houses)foreach(var resident in house.Residents)if(selected== $"{resident.Name} · Morador · Casa {house.Number}")return(house,resident);return null;}
    AuthorizationRecord? ActiveAuthorization(string visitor,string house)=>data.Authorizations.FirstOrDefault(a=>a.Active&&a.VisitorName==visitor&&a.House==house&&(a.Recurring||a.ValidUntil>=DateTime.Now));
    void ShowPeople()
    {
        AuditAccess("Acessou cadastros de moradores e visitantes");
        ClearContent("Pessoas e casas", "Cadastre casas, moradores, visitantes e prestadores.");
        var pageWidth=Math.Min(1550,Math.Max(1018,content.ClientSize.Width-52));var pageX=Math.Max(0,(content.ClientSize.Width-pageWidth)/2);
        var hcard=Card(pageX,80,355,220);content.Controls.Add(hcard);Label(hcard,"Cadastrar casa",18,16,14,navy,true);var hn=Input(hcard,"Número da casa",18,55,"Ex.: 12");Button(hcard,"ADICIONAR CASA",18,120,navy,()=>{if(string.IsNullOrWhiteSpace(hn.Text)||data.Houses.Any(x=>x.Number==hn.Text.Trim())){MessageBox.Show("Número inválido ou já cadastrado.");return;}data.Houses.Add(new HouseRecord{Number=hn.Text.Trim()});Save();ShowPeople();});
        var pcardWidth=pageWidth-380;var pcard=Card(pageX+380,80,pcardWidth,650);content.Controls.Add(pcard);Label(pcard,"Cadastrar visitante ou prestador",18,16,14,navy,true);
        var wide=pcardWidth>=900;var secondX=wide?410:18;var pn=Input(pcard,"Nome completo",18,55,"Nome");var type=Drop(pcard,"Tipo de cadastro",wide?410:18,wide?55:125,new[]{"Visitante","Prestador de serviço"});var docType=Drop(pcard,"Tipo de documento",18,wide?125:195,new[]{"RG","CNH"});var doc=Input(pcard,"Número do documento",wide?410:18,wide?125:265,"Documento");var phone=Input(pcard,"Telefone / WhatsApp",18,wide?195:335,"Telefone");var company=Input(pcard,"Empresa",secondX,wide?195:405,"Nome da empresa");var service=Input(pcard,"Tipo de serviço",secondX,wide?265:475,"Ex.: manutenção, entrega");
        var companyLabel=pcard.Controls.OfType<Label>().Last(l=>l.Text=="Empresa");var serviceLabel=pcard.Controls.OfType<Label>().Last(l=>l.Text=="Tipo de serviço");var photoX=wide?pcardWidth-230:405;
        var photo=new PictureBox{Left=photoX,Top=55,Width=190,Height=180,BorderStyle=BorderStyle.FixedSingle,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(241,245,248)};pcard.Controls.Add(photo);Label(pcard,"Foto da pessoa",photoX,35,9,Color.FromArgb(66,83,101),true);var photoPath=pendingGatePhotoPath;pendingGatePhotoPath="";if(photoPath.Length>0)photo.Image=ReadProtectedPhoto(photoPath);
        Button(pcard,"CAPTURAR FOTO",photoX,250,green,()=>{using var cam=new CameraCaptureForm();if(cam.ShowDialog(this)==DialogResult.OK&&cam.SavedPath is not null){photoPath=ProtectPhoto(cam.SavedPath);photo.Image=ReadProtectedPhoto(photoPath);}});
        Button(pcard,"CARREGAR FOTO",photoX,305,navy,()=>{using var dialog=new OpenFileDialog{Filter="Imagens|*.jpg;*.jpeg;*.png;*.bmp"};if(dialog.ShowDialog(this)==DialogResult.OK){photoPath=ProtectPhoto(dialog.FileName);photo.Image=ReadProtectedPhoto(photoPath);}});
        Label(pcard,"Gerenciar cadastro",photoX,365,9,Color.FromArgb(66,83,101),true);var managed= new ComboBox{Left=photoX,Top=388,Width=195,DropDownStyle=ComboBoxStyle.DropDownList};managed.Items.AddRange(data.People.Select(p=>$"{p.Name} · {p.Type}").ToArray());if(managed.Items.Count>0)managed.SelectedIndex=0;pcard.Controls.Add(managed);
        Button(pcard,"BLOQUEAR / LIBERAR",photoX,425,navy,()=>{var selection=managed.SelectedItem?.ToString();var record=data.People.FirstOrDefault(x=>selection?.StartsWith(x.Name+" ·",StringComparison.Ordinal)==true);if(record is null)return;record.Blocked=!record.Blocked;Save(record.Blocked?"Visitante bloqueado":"Bloqueio de visitante removido");ShowPeople();});
        Button(pcard,"EXCLUIR DADOS",photoX,475,Color.FromArgb(187,75,68),()=>{var selection=managed.SelectedItem?.ToString();var record=data.People.FirstOrDefault(x=>selection?.StartsWith(x.Name+" ·",StringComparison.Ordinal)==true);if(record is null)return;if(MessageBox.Show(this,$"Excluir os dados pessoais de {record.Name}? O histórico de acessos será anonimizado.","Excluir dados",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;if(record.PhotoPath.Length>0){var file=Path.Combine(DataDir,record.PhotoPath);if(File.Exists(file))File.Delete(file);}data.Authorizations.RemoveAll(a=>a.VisitorName==record.Name);foreach(var visit in data.Visits.Where(v=>v.Name==record.Name)){visit.Name="Pessoa excluída";visit.Type="Excluído";visit.Reason="Dados pessoais removidos";}data.People.Remove(record);Save("Dados pessoais excluídos por solicitação");ShowPeople();});
        var consentPerson=new CheckBox{Text="Confirmo o consentimento para cadastro e foto",Left=18,Top=585,AutoSize=true,Font=new Font("Segoe UI",9)};pcard.Controls.Add(consentPerson);var savePerson=new Button{Text="CADASTRAR PESSOA",Left=18,Top=535,Width=210,Height=42,BackColor=navy,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold)};savePerson.FlatAppearance.BorderSize=0;pcard.Controls.Add(savePerson);
        void UpdatePersonType(){var provider=type.SelectedItem?.ToString()=="Prestador de serviço";company.Visible=service.Visible=companyLabel.Visible=serviceLabel.Visible=provider;savePerson.Top=provider?535:405;companyLabel.Text="Empresa do prestador";}
        type.SelectedIndexChanged+=(_,_)=>UpdatePersonType();UpdatePersonType();
        savePerson.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(pn.Text)){MessageBox.Show("Informe o nome.");return;}if(photoPath.Length==0){MessageBox.Show("Capture uma foto ou carregue uma imagem real.");return;}if(!consentPerson.Checked){MessageBox.Show("Confirme que o consentimento foi obtido.");return;}var selectedType=type.SelectedItem?.ToString()??"Visitante";data.People.Add(new PersonRecord{Name=pn.Text.Trim(),Type=selectedType,DocumentType=docType.SelectedItem?.ToString()??"RG",Document=doc.Text.Trim(),Phone=phone.Text.Trim(),Company=selectedType=="Prestador de serviço"?company.Text.Trim():"",Service=selectedType=="Prestador de serviço"?service.Text.Trim():"",PhotoPath=photoPath,ConsentAt=DateTime.Now});Save("Cadastro de visitante/prestador");ShowPeople();};
        var rcard=Card(pageX,320,355,660);content.Controls.Add(rcard);Label(rcard,"Cadastrar morador",18,16,14,navy,true);var rn=Input(rcard,"Nome completo",18,55,"Nome");var rh=Drop(rcard,"Casa",18,125,data.Houses.Select(x=>x.Number).ToArray());var rcpf=Input(rcard,"CPF",18,195,"CPF");var rphone=Input(rcard,"Telefone / WhatsApp",18,265,"Telefone");var remail=Input(rcard,"E-mail",18,335,"E-mail");var residentPhoto="";Button(rcard,"CAPTURAR FOTO DO MORADOR",18,385,navy,()=>{using var cam=new CameraCaptureForm();if(cam.ShowDialog(this)==DialogResult.OK&&cam.SavedPath is not null)residentPhoto=ProtectPhoto(cam.SavedPath);});var resp=new CheckBox{Text="Responsável da casa",Left=18,Top=435,AutoSize=true};var residentConsent=new CheckBox{Text="Consentimento confirmado",Left=18,Top=458,AutoSize=true};rcard.Controls.Add(resp);rcard.Controls.Add(residentConsent);Button(rcard,"CADASTRAR MORADOR",18,485,green,()=>{var house=data.Houses.FirstOrDefault(x=>x.Number==rh.SelectedItem?.ToString());if(house is null||string.IsNullOrWhiteSpace(rn.Text)){MessageBox.Show("Cadastre uma casa e informe o nome do morador.");return;}if(residentPhoto.Length==0){MessageBox.Show("Capture uma foto real do morador.");return;}if(!residentConsent.Checked){MessageBox.Show("Confirme que o consentimento foi obtido.");return;}if(resp.Checked)foreach(var old in house.Residents)old.Responsible=false;house.Residents.Add(new ResidentRecord{Name=rn.Text.Trim(),Cpf=rcpf.Text.Trim(),Phone=rphone.Text.Trim(),Email=remail.Text.Trim(),PhotoPath=residentPhoto,Responsible=resp.Checked||house.Residents.Count==0,ConsentAt=DateTime.Now});Save("Cadastro de morador");ShowPeople();});
        Label(rcard,"Excluir dados de morador",18,550,9,Color.FromArgb(66,83,101),true);var removeResident=new ComboBox{Left=18,Top=573,Width=300,DropDownStyle=ComboBoxStyle.DropDownList};removeResident.Items.AddRange(data.Houses.SelectMany(h=>h.Residents.Select(r=>$"{r.Name} · Casa {h.Number}")).ToArray());if(removeResident.Items.Count>0)removeResident.SelectedIndex=0;rcard.Controls.Add(removeResident);Button(rcard,"EXCLUIR MORADOR",18,610,Color.FromArgb(187,75,68),()=>{var selected=removeResident.SelectedItem?.ToString();var entry=data.Houses.SelectMany(h=>h.Residents.Select(r=>(House:h,Resident:r))).FirstOrDefault(x=>selected==$"{x.Resident.Name} · Casa {x.House.Number}");if(entry.Resident is null)return;if(MessageBox.Show(this,$"Excluir os dados pessoais de {entry.Resident.Name}? O histórico será anonimizado.","Excluir dados",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;var resident=entry.Resident;var house=entry.House;if(resident.PhotoPath.Length>0){var file=Path.Combine(DataDir,resident.PhotoPath);if(File.Exists(file))File.Delete(file);}data.Users.RemoveAll(u=>u.Email.Equals(resident.Email,StringComparison.OrdinalIgnoreCase));data.Authorizations.RemoveAll(a=>a.House==house.Number&&a.Resident==resident.Name);foreach(var visit in data.Visits.Where(v=>v.Name==resident.Name)){visit.Name="Morador excluído";visit.Type="Excluído";visit.Reason="Dados pessoais removidos";}house.Residents.Remove(resident);if(!house.Residents.Any(r=>r.Responsible)&&house.Residents.Count>0)house.Residents[0].Responsible=true;Save("Dados pessoais de morador excluídos por solicitação");ShowPeople();});
        var list=Card(pageX,1000,pageWidth,450);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Casas e moradores",18,15,12,navy,true);var y=48;foreach(var h in data.Houses){Label(list,$"Casa {h.Number} · Responsável: {h.Responsible}",18,y,10,navy,true);y+=25;foreach(var r in h.Residents){Label(list,$"    {r.Name} {(r.Responsible?"· Responsável":"")} · {r.Phone}",28,y,9,Color.DimGray);y+=21;}}y+=10;Label(list,"Visitantes e prestadores cadastrados",18,y,12,navy,true);y+=32;foreach(var person in data.People){Label(list,$"{person.Name} · {person.Type} · {person.DocumentType}: {person.Document}",18,y,9,Color.DimGray);y+=22;}
    }
    void ShowAuthorizations()
    {
        AuditAccess("Acessou autorizações de visitantes");
        ClearContent("Autorizações de visita", "Cadastre a autorização informada pelo morador responsável e revise as recorrências.");
        var form=Card(0,80,420,435);content.Controls.Add(form);Label(form,"Nova autorização",18,16,14,navy,true);
        var visitors=Drop(form,"Visitante ou prestador",18,55,data.People.Where(p=>!p.Blocked).Select(p=>$"{p.Name} · {p.Type}").ToArray());
        var houses=Drop(form,"Casa de destino",18,125,data.Houses.Select(h=>h.Number).ToArray());
        var residents=new ComboBox{Left=18,Top=197,Width=350,DropDownStyle=ComboBoxStyle.DropDownList};residents.Items.AddRange(data.Houses.SelectMany(h=>h.Residents.Select(r=>$"{r.Name} · Casa {h.Number}")).ToArray());if(residents.Items.Count>0)residents.SelectedIndex=0;Label(form,"Morador que autorizou",18,175,9,Color.FromArgb(66,83,101),true);form.Controls.Add(residents);
        var until=new DateTimePicker{Left=18,Top=263,Width=350,Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",Value=DateTime.Now.AddDays(30)};Label(form,"Válida até",18,239,9,Color.FromArgb(66,83,101),true);form.Controls.Add(until);
        var recurring=new CheckBox{Text="Autorização recorrente",Left=18,Top=305,AutoSize=true};form.Controls.Add(recurring);
        Button(form,"SALVAR AUTORIZAÇÃO",18,350,green,()=>{var visitor=visitors.SelectedItem?.ToString();var house=houses.SelectedItem?.ToString();var resident= residents.SelectedItem?.ToString();var name=visitor?.Split(" · ")[0];var who=resident?.Split(" · Casa ")[0];if(name is null||house is null||who is null){MessageBox.Show("Cadastre casas, moradores e visitantes antes de autorizar.");return;}if(!resident!.EndsWith("Casa "+house,StringComparison.Ordinal)){MessageBox.Show("Selecione um morador da casa escolhida.");return;}data.Authorizations.Add(new AuthorizationRecord{VisitorName=name,House=house,Resident=who,ValidUntil=until.Value,Recurring=recurring.Checked});Save("Autorização de visita cadastrada");ShowAuthorizations();});
        var list=Card(440,80,content.ClientSize.Width-485,540);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Autorizações cadastradas",18,16,14,navy,true);
        var grid=new DataGridView{Left=16,Top=52,Width=list.Width-32,Height=list.Height-110,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,DataSource=data.Authorizations.Select((a,i)=>new{Índice=i,Visitante=a.VisitorName,Casa=a.House,Morador=a.Resident,Recorrente=a.Recurring?"Sim":"Não",Validade=a.ValidUntil.ToString("dd/MM/yyyy HH:mm"),Status=a.Active?"Ativa":"Revogada"}).ToList()};list.Controls.Add(grid);
        Button(list,"REVOGAR SELECIONADA",16,list.Height-48,Color.FromArgb(187,75,68),()=>{if(grid.CurrentRow is null)return;var index=Convert.ToInt32(grid.CurrentRow.Cells["Índice"].Value);if(index>=0&&index<data.Authorizations.Count){data.Authorizations[index].Active=false;Save("Autorização revogada");ShowAuthorizations();}});
    }
    void ShowSettings()
    {
        ClearContent("Configuração e notificações", "E-mail central para avisos de encomenda e reservas; o segredo fica protegido localmente pelo Windows.");
        var form=Card(0,80,530,570);content.Controls.Add(form);Label(form,"Servidor SMTP",18,18,15,navy,true);
        var host=Input(form,"Servidor",18,60,"smtp.exemplo.com");host.Text=data.Mail.Host;var port=Input(form,"Porta",18,130,"587");port.Text=data.Mail.Port.ToString();var user=Input(form,"Usuário SMTP",18,200,"conta@exemplo.com");user.Text=data.Mail.User;var password=Input(form,"Senha SMTP",18,270,"Senha");password.UseSystemPasswordChar=true;var from=Input(form,"Remetente",18,340,"portaria@condominio.com.br");from.Text=data.Mail.From;var tls=new CheckBox{Text="Usar TLS/SSL",Left=18,Top=410,Checked=data.Mail.UseTls,AutoSize=true};form.Controls.Add(tls);
        Button(form,"SALVAR CONFIGURAÇÃO",18,455,green,()=>{if(!int.TryParse(port.Text,out var p)||p<1||p>65535){MessageBox.Show("Informe uma porta SMTP válida.");return;}data.Mail=new MailConfig{Host=host.Text.Trim(),Port=p,User=user.Text.Trim(),EncryptedPassword=string.IsNullOrWhiteSpace(password.Text)?data.Mail.EncryptedPassword:ProtectSecret(password.Text),From=from.Text.Trim(),UseTls=tls.Checked};Save("Configuração SMTP alterada");MessageBox.Show("Configuração salva. Use o botão de teste para validar o envio.");});
        var right=Card(555,80,content.ClientSize.Width-600,570);right.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(right);Label(right,"Testar envio",18,18,15,navy,true);var to=Input(right,"Enviar e-mail de teste para",18,60,"seu-email@exemplo.com");Button(right,"ENVIAR TESTE",18,120,navy,async()=>await SendTestEmail(to.Text.Trim()));
        Label(right,"Histórico de notificações",18,190,13,navy,true);var y=225;foreach(var n in data.Notifications.Take(13)){Label(right,$"{n.At:dd/MM HH:mm} · {n.Channel} · {n.Recipient} · {n.Result}",18,y,8,n.Result=="Sucesso"?green:Color.Firebrick);y+=23;}
        Button(right,"ABRIR WHATSAPP",18,535,green,()=>{var phone=Prompt("Digite o telefone com DDD para abrir wa.me:","WhatsApp");if(phone is not null)OpenWhatsApp(phone,"Olá, mensagem da portaria Quinta de Tamboré.");});
        var rules=Card(0,670,530,610);content.Controls.Add(rules);Label(rules,"Regras da quadra e lembretes",18,16,14,navy,true);
        var weekly=Input(rules,"Limite de reservas por casa por semana",18,55,"2");weekly.Text=data.Config.WeeklyReservationLimit.ToString();var duration=Input(rules,"Duração (minutos)",18,125,"60");duration.Text=data.Config.ReservationDurationMinutes.ToString();var advance=Input(rules,"Antecedência máxima (dias)",18,195,"30");advance.Text=data.Config.MaxAdvanceDays.ToString();var cancelHours=Input(rules,"Prazo para cancelar (horas)",18,265,"2");cancelHours.Text=data.Config.CancellationDeadlineHours.ToString();var opens=Input(rules,"Quadra abre (HH:mm)",18,335,"07:00");opens.Text=data.Config.CourtOpens;var closes=Input(rules,"Quadra fecha (HH:mm)",18,405,"22:00");closes.Text=data.Config.CourtCloses;var reminder=Input(rules,"Lembrete de encomenda após (dias; 0 desativa)",18,475,"0");reminder.Text=data.Config.PackageReminderDays.ToString();
        Button(rules,"SALVAR REGRAS",18,545,green,()=>{if(!int.TryParse(weekly.Text,out var w)||w<1||w>20||!int.TryParse(duration.Text,out var d)||d<15||d>240||!int.TryParse(advance.Text,out var a)||a<1||a>365||!int.TryParse(cancelHours.Text,out var c)||c<0||c>168||!TimeSpan.TryParse(opens.Text,out var opening)||!TimeSpan.TryParse(closes.Text,out var closing)||opening>=closing||!int.TryParse(reminder.Text,out var rd)||rd<0||rd>365){MessageBox.Show("Confira os limites e horários informados.");return;}data.Config=new AppConfig{WeeklyReservationLimit=w,ReservationDurationMinutes=d,MaxAdvanceDays=a,CancellationDeadlineHours=c,CourtOpens=opening.ToString(@"hh\:mm"),CourtCloses=closing.ToString(@"hh\:mm"),PackageReminderDays=rd};Save("Regras de reserva e lembretes alteradas");MessageBox.Show("Regras salvas.");});
    }
    void ShowUsers()
    {
        AuditAccess("Acessou gerenciamento de usuários");ClearContent("Usuários e perfis", "Contas com senha protegida. Contas de morador ficam vinculadas a uma casa.");
        var form=Card(0,80,400,470);content.Controls.Add(form);Label(form,"Criar usuário",18,16,14,navy,true);var name=Input(form,"Nome",18,55,"Nome completo");var email=Input(form,"E-mail",18,125,"email@exemplo.com");var role=Drop(form,"Perfil",18,195,new[]{"Administrador","Porteiro","Morador"});var house=Drop(form,"Casa (somente morador)",18,265,data.Houses.Select(h=>h.Number).ToArray());var pass=Input(form,"Senha (mínimo 10 caracteres)",18,335,"Senha");pass.UseSystemPasswordChar=true;
        Button(form,"CRIAR USUÁRIO",18,400,green,()=>{if(name.Text.Trim().Length<2||!email.Text.Contains('@')||pass.Text.Length<10){MessageBox.Show("Preencha nome, e-mail válido e senha com pelo menos 10 caracteres.");return;}if(data.Users.Any(u=>u.Email.Equals(email.Text.Trim(),StringComparison.OrdinalIgnoreCase))){MessageBox.Show("Já existe uma conta com esse e-mail.");return;}var selectedRole=role.SelectedItem?.ToString()??"Porteiro";if(selectedRole=="Morador"&&house.SelectedItem is null){MessageBox.Show("Selecione a casa do morador.");return;}var salt=RandomNumberGenerator.GetBytes(16);data.Users.Add(new UserAccount{Name=name.Text.Trim(),Email=email.Text.Trim(),Role=selectedRole,House=selectedRole=="Morador"?house.SelectedItem!.ToString()!:"",Salt=Convert.ToBase64String(salt),Hash=Hash(pass.Text,salt)});Save("Conta "+selectedRole+" criada");ShowUsers();});
        var list=Card(420,80,content.ClientSize.Width-465,470);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Contas cadastradas",18,16,14,navy,true);var y=58;foreach(var u in data.Users){Label(list,$"{u.Name} · {u.Role}{(u.House.Length>0?" · Casa "+u.House:"")} · {u.Email}{(u.Active?"":" · INATIVO")}",18,y,9,u.Active?Color.DimGray:Color.Firebrick);y+=28;}
    }
    void ShowResidentHome()
    {
        AuditAccess("Morador acessou o portal local");ClearContent("Olá, "+operatorName,operatorHouse.Length>0?"Casa "+operatorHouse+" · seus serviços do condomínio":"Acesso de morador sem casa associada. Fale com a administração.");
        var p=Card(0,80,content.ClientSize.Width-70,330);p.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(p);Label(p,"Minhas encomendas pendentes",18,16,14,navy,true);var y=55;foreach(var item in data.Packages.Where(x=>x.House==operatorHouse&&x.Status=="Aguardando retirada")){Label(p,$"{item.ReceivedAt:dd/MM HH:mm} · {item.Type} · {item.Packaging} · {item.Note}",18,y,10,Color.DimGray);y+=30;}if(y==55)Label(p,"Nenhuma encomenda aguardando retirada.",18,y,10,Color.Gray);Label(p,"Próximas reservas",18,y+24,13,navy,true);y+=58;foreach(var book in data.Bookings.Where(x=>x.House==operatorHouse&&x.Status=="Reservada"&&x.StartsAt>DateTime.Now).OrderBy(x=>x.StartsAt).Take(5)){Label(p,$"{book.StartsAt:dd/MM/yyyy HH:mm} · Quadra · {book.Attendance}",18,y,10,Color.DimGray);y+=28;}
    }
    void ShowResidentAuthorization()
    {
        ClearContent("Autorizar visitante",$"Casa {operatorHouse} · a autorização será vinculada à sua conta.");var form=Card(0,80,460,440);content.Controls.Add(form);Label(form,"Autorização de acesso",18,16,14,navy,true);
        var visitor=Drop(form,"Visitante cadastrado",18,55,data.People.Where(x=>!x.Blocked).Select(x=>$"{x.Name} · {x.Type}").ToArray());var valid= new DateTimePicker{Left=18,Top=147,Width=360,Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",Value=DateTime.Now.AddDays(30)};Label(form,"Válida até",18,115,9,Color.FromArgb(66,83,101),true);form.Controls.Add(valid);var recurrent=new CheckBox{Text="Autorização recorrente",Left=18,Top=185,AutoSize=true};form.Controls.Add(recurrent);
        Button(form,"AUTORIZAR",18,235,green,()=>{var name=visitor.SelectedItem?.ToString()?.Split(" · ")[0];var home=data.Houses.FirstOrDefault(h=>h.Number==operatorHouse);var resident=home?.Residents.FirstOrDefault(r=>r.Email.Equals(operatorEmail,StringComparison.OrdinalIgnoreCase));if(home is null||name is null||resident is null){MessageBox.Show("A casa, o morador ou o visitante não está vinculado ao cadastro. Peça à administração para concluir a associação.");return;}data.Authorizations.Add(new AuthorizationRecord{VisitorName=name,House=home.Number,Resident=resident.Name,ValidUntil=valid.Value,Recurring=recurrent.Checked});Save("Morador autorizou visitante");MessageBox.Show("Autorização salva.");ShowResidentAuthorization();});
        var y=285;foreach(var a in data.Authorizations.Where(a=>a.House==operatorHouse&&a.Resident==operatorName&&a.Active)){Label(form,$"{a.VisitorName} · {(a.Recurring?"Recorrente":$"até {a.ValidUntil:dd/MM/yyyy}")}",18,y,9,Color.DimGray);y+=24;}
    }
    static string ProtectSecret(string secret)=>Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(secret),null,DataProtectionScope.CurrentUser));
    string UnprotectSecret(string secret){try{return Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(secret),null,DataProtectionScope.CurrentUser));}catch{return "";}}
    async Task SendTestEmail(string recipient)
    {
        if(!recipient.Contains('@')){MessageBox.Show("Informe um e-mail válido.");return;}
        await SendEmail(recipient,"Teste de notificação — Quinta de Tamboré","Este é um teste de envio do sistema de portaria.");
        var result=data.Notifications.FirstOrDefault();MessageBox.Show(result?.Result=="Sucesso"?"E-mail de teste enviado.":"O envio falhou. Confira host, porta, usuário, senha e TLS em Configuração.");ShowSettings();
    }
    async Task SendEmail(string recipient,string subject,string body,string attachmentPath="")
    {
        try
        {
            if(string.IsNullOrWhiteSpace(data.Mail.Host)||string.IsNullOrWhiteSpace(data.Mail.From))throw new InvalidOperationException("Configure o SMTP antes de enviar notificações.");
            using var smtp=new SmtpClient(data.Mail.Host,data.Mail.Port){EnableSsl=data.Mail.UseTls,DeliveryMethod=SmtpDeliveryMethod.Network,Timeout=20000};if(data.Mail.User.Length>0)smtp.Credentials=new NetworkCredential(data.Mail.User,UnprotectSecret(data.Mail.EncryptedPassword));
            using var message=new MailMessage(data.Mail.From,recipient,subject,body);MemoryStream? attachmentBuffer=null;if(!string.IsNullOrWhiteSpace(attachmentPath)){var protectedBytes=ProtectedData.Unprotect(File.ReadAllBytes(Path.Combine(DataDir,attachmentPath)),null,DataProtectionScope.CurrentUser);using var original=new MemoryStream(protectedBytes);using var image=Image.FromStream(original);attachmentBuffer=new MemoryStream();image.Save(attachmentBuffer,System.Drawing.Imaging.ImageFormat.Png);attachmentBuffer.Position=0;message.Attachments.Add(new Attachment(attachmentBuffer,"foto-encomenda.png","image/png"));}try{await smtp.SendMailAsync(message);}finally{attachmentBuffer?.Dispose();}
            data.Notifications.Insert(0,new NotificationRecord{Channel="E-mail",Recipient=recipient,Result="Sucesso",Details=subject});Save("Notificação enviada por e-mail");
        }
        catch(Exception ex){data.Notifications.Insert(0,new NotificationRecord{Channel="E-mail",Recipient=recipient,Result="Erro",Details=ex.Message});Save("Falha de notificação por e-mail");}
    }
    static void OpenWhatsApp(string phone,string message)
    {
        var digits=new string(phone.Where(char.IsDigit).ToArray());if(digits.Length<10){MessageBox.Show("Informe o telefone com DDD.");return;}if(!digits.StartsWith("55"))digits="55"+digits;var url="https://wa.me/"+digits+"?text="+Uri.EscapeDataString(message);Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    }
    void ShowHistory()
    {
        AuditAccess("Acessou histórico de portaria");
        ClearContent("Histórico", "Registros de acesso mais recentes. Pesquise por nome, casa, tipo ou decisão e exporte os resultados em CSV.");var card=Card(0,80,content.ClientSize.Width-70,content.ClientSize.Height-100);card.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;content.Controls.Add(card);
        var search=new TextBox{Left=16,Top=16,Width=340,Height=34,PlaceholderText="Buscar nome, casa ou decisão",Font=new Font("Segoe UI",10)};card.Controls.Add(search);
        var export=new Button{Text="EXPORTAR CSV",Left=370,Top=14,Width=140,Height=36,BackColor=navy,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};export.FlatAppearance.BorderSize=0;card.Controls.Add(export);
        var grid=new DataGridView{Left=16,Top=62,Width=card.Width-32,Height=card.Height-78,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AutoGenerateColumns=true,AllowUserToAddRows=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};card.Controls.Add(grid);
        void RefreshRows(){var q=search.Text.Trim();grid.DataSource=data.Visits.Where(x=>q.Length==0||$"{x.Name} {x.Type} {x.House} {x.Decision} {x.Guard}".Contains(q,StringComparison.OrdinalIgnoreCase)).Select(x=>new{Data=x.At.ToString("dd/MM/yyyy HH:mm"),x.Name,x.Type,x.House,x.Decision,x.Reason,Porteiro=x.Guard}).ToList();}
        search.TextChanged+=(_,_)=>RefreshRows();RefreshRows();
        export.Click+=(_,_)=>{using var dialog=new SaveFileDialog{Filter="Arquivo CSV (*.csv)|*.csv",FileName=$"historico-portaria-{DateTime.Now:yyyyMMdd}.csv"};if(dialog.ShowDialog(this)!=DialogResult.OK)return;var q=search.Text.Trim();var rows=data.Visits.Where(x=>q.Length==0||$"{x.Name} {x.Type} {x.House} {x.Decision} {x.Guard}".Contains(q,StringComparison.OrdinalIgnoreCase));var sb=new StringBuilder("Data;Pessoa;Tipo;Casa;Decisao;Motivo;Porteiro\r\n");foreach(var r in rows)sb.AppendLine(string.Join(';',new[]{r.At.ToString("dd/MM/yyyy HH:mm"),r.Name,r.Type,r.House,r.Decision,r.Reason,r.Guard}.Select(EscapeCsv)));File.WriteAllText(dialog.FileName,"\uFEFF"+sb.ToString(),Encoding.UTF8);MessageBox.Show("Arquivo CSV exportado.");};
    }
    void ShowAudit()
    {
        AuditAccess("Administrador consultou auditoria");ClearContent("Auditoria de dados", "Acessos a cadastros, alterações e decisões registrados pelo aplicativo.");var card=Card(0,80,content.ClientSize.Width-70,content.ClientSize.Height-100);card.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;content.Controls.Add(card);
        var search=new TextBox{Left=16,Top=16,Width=340,PlaceholderText="Buscar usuário ou ação",Font=new Font("Segoe UI",10)};card.Controls.Add(search);var grid=new DataGridView{Left=16,Top=58,Width=card.Width-32,Height=card.Height-74,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None};card.Controls.Add(grid);
        void RefreshRows(){var q=search.Text.Trim();grid.DataSource=data.Audit.Where(a=>q.Length==0||$"{a.Actor} {a.Action}".Contains(q,StringComparison.OrdinalIgnoreCase)).Select(a=>new{Data=a.At.ToString("dd/MM/yyyy HH:mm:ss"),Usuário=a.Actor,Ação=a.Action}).ToList();}search.TextChanged+=(_,_)=>RefreshRows();RefreshRows();
    }
    static string EscapeCsv(string value)=>"\""+(value??"").Replace("\"","\"\"")+"\"";
    void ShowPackages()
    {
        if(operatorRole=="Morador"){AuditAccess("Morador consultou encomendas");ClearContent("Minhas encomendas",$"Casa {operatorHouse} · acompanhe as encomendas aguardando retirada.");var mine=Card(0,80,content.ClientSize.Width-70,480);mine.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(mine);var yy=24;foreach(var item in data.Packages.Where(x=>x.House==operatorHouse)){Label(mine,$"{item.ReceivedAt:dd/MM/yyyy HH:mm} · {item.Type} · {item.Packaging} · {item.Status}{(item.CollectedAt.HasValue?$" · retirada {item.CollectedAt:dd/MM HH:mm} por {item.CollectedBy}":"")} · {item.Note}",20,yy,10,Color.DimGray);yy+=30;}if(yy==24)Label(mine,"Nenhuma encomenda cadastrada.",20,yy,10,Color.Gray);return;}
        ClearContent("Encomendas e correspondência", "Registre entregas e acompanhe retiradas por casa.");
        var form=Card(0,80,365,735);content.Controls.Add(form);Label(form,"Cadastrar encomenda",18,16,14,navy,true);
        var packagePhoto="";var house=Drop(form,"Casa",18,55,data.Houses.Select(x=>x.Number).ToArray());var kind=Input(form,"Tipo da encomenda",18,125,"Caixa, envelope...");var package=Input(form,"Embalagem",18,195,"Caixa, envelope, saco...");var note=Input(form,"Observação",18,265,"Ex.: recebido na portaria");var photoState=Label(form,"Foto não adicionada",18,310,8,Color.Gray);
        Button(form,"CAPTURAR FOTO",18,335,green,()=>{using var camera=new CameraCaptureForm();if(camera.ShowDialog(this)==DialogResult.OK&&camera.SavedPath is not null){packagePhoto=ProtectPhoto(camera.SavedPath);photoState.Text="Foto capturada e protegida.";}});
        Button(form,"CARREGAR FOTO",185,335,navy,()=>{using var d=new OpenFileDialog{Filter="Imagens|*.jpg;*.jpeg;*.png;*.bmp"};if(d.ShowDialog(this)==DialogResult.OK){packagePhoto=ProtectPhoto(d.FileName);photoState.Text="Foto carregada e protegida.";}});
        var weight=Input(form,"Peso (ex.: 1,2 kg)",18,390,"Peso");var height=Input(form,"Altura (cm ou mm)",18,460,"Altura");var width=Input(form,"Largura (cm ou mm)",18,530,"Largura");var depth=Input(form,"Profundidade (cm ou mm)",18,600,"Profundidade");
        Button(form,"SALVAR ENCOMENDA",18,665,green,()=>{var h=data.Houses.FirstOrDefault(x=>x.Number==house.SelectedItem?.ToString());if(h is null){MessageBox.Show("Cadastre uma casa antes.");return;}if(packagePhoto.Length==0){MessageBox.Show("Adicione a foto da encomenda.");return;}var record=new PackageRecord{House=h.Number,Resident=h.Responsible,Type=kind.Text.Trim(),Packaging=package.Text.Trim(),PhotoPath=packagePhoto,Weight=weight.Text.Trim(),Height=height.Text.Trim(),Width=width.Text.Trim(),Depth=depth.Text.Trim(),Note=note.Text.Trim()};data.Packages.Insert(0,record);Save("Encomenda recebida");var resident=h.Residents.FirstOrDefault(r=>r.Responsible)??h.Residents.FirstOrDefault();if(resident?.Email is {Length:>3} email)_=SendEmail(email,"Encomenda aguardando retirada — Casa "+h.Number,$"Olá {resident.Name}, uma encomenda ({record.Type}) chegou em {record.ReceivedAt:dd/MM/yyyy HH:mm}. Peso: {record.Weight}. Dimensões: {record.Height} × {record.Width} × {record.Depth}. {record.Note}",record.PhotoPath);MessageBox.Show("Encomenda registrada. O sistema tentou notificar o morador responsável por e-mail, se configurado.");ShowPackages();});
        var list=Card(385,80,content.ClientSize.Width-430,530);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Pendentes de retirada",18,16,14,navy,true);
        var grid=new DataGridView{Left=16,Top=52,Width=list.Width-32,Height=list.Height-116,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,RowHeadersVisible=false,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,DataSource=data.Packages.Where(x=>x.Status=="Aguardando retirada").Select(x=>new{Id=x.Id,Casa=x.House,Morador=x.Resident,Tipo=x.Type,Embalagem=x.Packaging,Recebido=x.ReceivedAt.ToString("dd/MM HH:mm"),x.Note}).ToList()};list.Controls.Add(grid);if(grid.Columns["Id"] is not null)grid.Columns["Id"]!.Visible=false;
        Button(list,"REGISTRAR RETIRADA",16,list.Height-50,navy,()=>{if(grid.CurrentRow is null){MessageBox.Show("Selecione uma encomenda pendente.");return;}var id=grid.CurrentRow.Cells["Id"].Value?.ToString();var record=data.Packages.FirstOrDefault(x=>x.Id==id&&x.Status=="Aguardando retirada");if(record is null)return;var name=Prompt("Quem retirou a encomenda?","Retirada");if(string.IsNullOrWhiteSpace(name))return;record.Status="Retirada";record.CollectedBy=name;record.CollectedAt=DateTime.Now;Save("Encomenda retirada");ShowPackages();});
        Button(list,"WHATSAPP DO RESPONSÁVEL",180,list.Height-50,green,()=>{if(grid.CurrentRow is null){MessageBox.Show("Selecione uma encomenda pendente.");return;}var id=grid.CurrentRow.Cells["Id"].Value?.ToString();var record=data.Packages.FirstOrDefault(x=>x.Id==id&&x.Status=="Aguardando retirada");var resident=record is null?null:data.Houses.FirstOrDefault(h=>h.Number==record.House)?.Residents.FirstOrDefault(r=>r.Responsible);if(resident is null||string.IsNullOrWhiteSpace(resident.Phone)||record is null){MessageBox.Show("A casa ainda não tem responsável com telefone cadastrado.");return;}OpenWhatsApp(resident.Phone,$"Olá {resident.Name}, sua encomenda ({record.Type}) chegou na portaria em {record.ReceivedAt:dd/MM HH:mm}. {record.Note}");data.Notifications.Insert(0,new NotificationRecord{Channel="WhatsApp (link)",Recipient=resident.Phone,Result="Conversa aberta",Details="Encomenda"});Save("Link de WhatsApp aberto");});
        var hist=Card(0,555,content.ClientSize.Width-45,350);hist.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(hist);Label(hist,"Histórico de encomendas",18,16,13,navy,true);var y=52;foreach(var p in data.Packages.Take(12)){Label(hist,$"Casa {p.House} · {p.Type} · {p.Status} · {p.ReceivedAt:dd/MM HH:mm} {(p.CollectedBy.Length>0?"· retirado por "+p.CollectedBy:"")}",18,y,9,Color.DimGray);y+=22;}
    }
    void ShowBookings()
    {
        ClearContent("Reservas da quadra", "Agendamento local com verificação de conflito de horário.");
        var form=Card(0,80,365,390);content.Controls.Add(form);Label(form,"Nova reserva",18,16,14,navy,true);var allowedHouses=operatorRole=="Morador"?data.Houses.Where(x=>x.Number==operatorHouse).ToList():data.Houses;var house=Drop(form,"Casa",18,55,allowedHouses.Select(x=>x.Number).ToArray());var day=new DateTimePicker{Left=18,Top=147,Width=300,Format=DateTimePickerFormat.Custom,CustomFormat="dd/MM/yyyy HH:mm",MinDate=DateTime.Today,MaxDate=DateTime.Today.AddDays(data.Config.MaxAdvanceDays),ShowUpDown=true};Label(form,"Data e hora",18,115,9,Color.FromArgb(66,83,101),true);form.Controls.Add(day);
        Button(form,"RESERVAR QUADRA",18,210,green,()=>{var h=data.Houses.FirstOrDefault(x=>x.Number==house.SelectedItem?.ToString());var start=day.Value;var duration=TimeSpan.FromMinutes(data.Config.ReservationDurationMinutes);if(h is null){MessageBox.Show("Cadastre uma casa antes.");return;}if(start<DateTime.Now.AddMinutes(10)){MessageBox.Show("A reserva deve começar pelo menos em 10 minutos.");return;}if(start>DateTime.Now.AddDays(data.Config.MaxAdvanceDays)){MessageBox.Show("A antecedência máxima configurada foi excedida.");return;}if(TimeSpan.TryParse(data.Config.CourtOpens,out var opening)&&TimeSpan.TryParse(data.Config.CourtCloses,out var closing)&&(start.TimeOfDay<opening||start.TimeOfDay+duration>closing)){MessageBox.Show("Escolha um horário dentro do funcionamento da quadra.");return;}if(data.Bookings.Any(x=>x.Status=="Reservada"&&x.StartsAt<start.Add(duration)&&x.StartsAt.AddMinutes(data.Config.ReservationDurationMinutes)>start)){MessageBox.Show("Esse horário já está reservado.");return;}var dayDiff=(7+(int)DateTime.Today.DayOfWeek-1)%7;var weekStart=DateTime.Today.AddDays(-dayDiff);if(data.Bookings.Count(x=>x.House==h.Number&&x.Status=="Reservada"&&x.StartsAt>=weekStart&&x.StartsAt<weekStart.AddDays(7))>=data.Config.WeeklyReservationLimit){MessageBox.Show("O limite semanal desta casa foi atingido.");return;}var booking=new BookingRecord{House=h.Number,Resident=h.Responsible,StartsAt=start};data.Bookings.Add(booking);Save("Reserva de quadra criada");var resident=h.Residents.FirstOrDefault(r=>r.Responsible)??h.Residents.FirstOrDefault();if(resident?.Email is {Length:>3} email)_=SendEmail(email,"Reserva confirmada — Quinta de Tamboré",$"Reserva da quadra confirmada para {start:dd/MM/yyyy HH:mm} por {data.Config.ReservationDurationMinutes} minutos. Casa {h.Number}.");ShowBookings();});
        var list=Card(385,80,content.ClientSize.Width-430,650);list.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;content.Controls.Add(list);Label(list,"Agenda da quadra",18,16,14,navy,true);var grid=new DataGridView{Left=16,Top=52,Width=list.Width-32,Height=list.Height-112,Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right,ReadOnly=true,AllowUserToAddRows=false,RowHeadersVisible=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White,BorderStyle=BorderStyle.None,DataSource=data.Bookings.Where(x=>x.Status=="Reservada"&&(operatorRole!="Morador"||x.House==operatorHouse)).OrderBy(x=>x.StartsAt).Select(x=>new{Id=x.Id,Data=x.StartsAt.ToString("dd/MM/yyyy HH:mm"),Casa=x.House,Morador=x.Resident,Comparecimento=x.Attendance}).ToList()};list.Controls.Add(grid);if(grid.Columns["Id"] is not null)grid.Columns["Id"]!.Visible=false;
        Button(list,"CANCELAR SELECIONADA",16,list.Height-50,Color.FromArgb(187,75,68),()=>{if(grid.CurrentRow is null)return;var id=grid.CurrentRow.Cells["Id"].Value?.ToString();var booking=data.Bookings.FirstOrDefault(x=>x.Id==id&&x.Status=="Reservada");if(booking is null)return;if(booking.StartsAt<DateTime.Now.AddHours(data.Config.CancellationDeadlineHours)){MessageBox.Show($"Cancelamento permitido até {data.Config.CancellationDeadlineHours} horas antes.");return;}booking.Status="Cancelada";Save("Reserva cancelada");var resident=data.Houses.FirstOrDefault(h=>h.Number==booking.House)?.Residents.FirstOrDefault(r=>r.Responsible);if(resident?.Email is {Length:>3} mail)_=SendEmail(mail,"Reserva cancelada — Quinta de Tamboré",$"A reserva da quadra em {booking.StartsAt:dd/MM/yyyy HH:mm} foi cancelada.");ShowBookings();});
        if(operatorRole!="Morador")Button(list,"MARCAR PRESENÇA",185,list.Height-50,navy,()=>{if(grid.CurrentRow is null)return;var id=grid.CurrentRow.Cells["Id"].Value?.ToString();var booking=data.Bookings.FirstOrDefault(x=>x.Id==id);if(booking is null)return;var result=Prompt("Informe S para compareceu ou N para não compareceu:","Presença da reserva");if(result is null)return;booking.Attendance=result.Trim().Equals("S",StringComparison.OrdinalIgnoreCase)?"Compareceu":result.Trim().Equals("N",StringComparison.OrdinalIgnoreCase)?"Não compareceu":booking.Attendance;Save("Comparecimento de reserva atualizado");ShowBookings();});
    }
    static string? Prompt(string text,string title){using var form=new Form{Text=title,Width=380,Height=170,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog};var label=new Label{Text=text,Left=16,Top=18,AutoSize=true};var input=new TextBox{Left=16,Top=48,Width=330};var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Left=260,Top=88,Width=86};form.Controls.AddRange([label,input,ok]);form.AcceptButton=ok;return form.ShowDialog()==DialogResult.OK?input.Text:null;}
    static string ProtectPhoto(string sourcePath){var folder=Path.Combine(DataDir,"photos");Directory.CreateDirectory(folder);var name=Guid.NewGuid().ToString("N")+".qphoto";var bytes=File.ReadAllBytes(sourcePath);var encrypted=ProtectedData.Protect(bytes,null,DataProtectionScope.CurrentUser);File.WriteAllBytes(Path.Combine(folder,name),encrypted);return Path.Combine("photos",name);}
    static Image? ReadProtectedPhoto(string relativePath){try{var full=Path.Combine(DataDir,relativePath);var bytes=ProtectedData.Unprotect(File.ReadAllBytes(full),null,DataProtectionScope.CurrentUser);using var ms=new MemoryStream(bytes);using var image=Image.FromStream(ms);return new Bitmap(image);}catch{return null;}}
    Panel Card(int x,int y,int w,int h)=>new(){Left=x,Top=y,Width=w,Height=h,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Anchor=AnchorStyles.Top|AnchorStyles.Left};
    Label Label(Control host,string text,int x,int y,int size,Color color,bool bold=false){var label=new Label{Text=text,Left=x,Top=y,AutoSize=true,Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color};host.Controls.Add(label);return label;}
    TextBox Input(Control host,string label,int x,int y,string placeholder){Label(host,label,x,y,9,Color.FromArgb(66,83,101),true);var t=new TextBox{Left=x,Top=y+22,Width=Math.Min(360,host.Width-x-38),Height=29,Text=placeholder=="Nome"?"": "",Font=new Font("Segoe UI",10)};host.Controls.Add(t);return t;}
    ComboBox Drop(Control host,string label,int x,int y,string[] values){Label(host,label,x,y,9,Color.FromArgb(66,83,101),true);var c=new ComboBox{Left=x,Top=y+22,Width=Math.Min(360,host.Width-x-38),DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",10)};c.Items.AddRange(values);if(c.Items.Count>0)c.SelectedIndex=0;host.Controls.Add(c);return c;}
    void Button(Control host,string text,int x,int y,Color color,Action action){var b=new Button{Text=text,Left=x,Top=y,Width=150,Height=42,BackColor=color,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Font=new Font("Segoe UI",9,FontStyle.Bold),Cursor=Cursors.Hand};b.FlatAppearance.BorderSize=0;b.Click+=(_,_)=>action();host.Controls.Add(b);}
}

public sealed class UpdateProgressForm : Form
{
    readonly Label status=new(){Left=22,Top=24,Width=430,Height=42,Text="Conectando ao GitHub para baixar a atualização...",AutoEllipsis=true};
    readonly ProgressBar progress=new(){Left=22,Top=78,Width=430,Height=22,Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=24};
    public CancellationTokenSource Cancellation {get;}=new();
    public UpdateProgressForm()
    {
        Text="Atualizando Portaria";Width=500;Height=205;MinimumSize=new Size(500,205);MaximumSize=new Size(500,205);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;ControlBox=false;BackColor=Color.White;Font=new Font("Segoe UI",9);
        var title=new Label{Text="Baixando a atualização",Left=22,Top=16,Width=430,Font=new Font("Segoe UI",12,FontStyle.Bold),ForeColor=Color.FromArgb(27,53,78)};Controls.AddRange([title,status,progress]);
        var cancel=new Button{Text="CANCELAR",Left=337,Top=116,Width=115,Height=36,FlatStyle=FlatStyle.Flat,ForeColor=Color.FromArgb(83,101,120),BackColor=Color.FromArgb(243,246,249)};cancel.Click+=(_,_)=>{cancel.Enabled=false;status.Text="Cancelando download...";Cancellation.Cancel();};Controls.Add(cancel);
    }
    public void SetProgress(long received,long? total)
    {
        if(IsDisposed)return;if(InvokeRequired){BeginInvoke(()=>SetProgress(received,total));return;}
        if(total is >0){progress.Style=ProgressBarStyle.Continuous;progress.Value=(int)Math.Clamp(received*100/total.Value,0,100);status.Text=$"Baixado {FormatSize(received)} de {FormatSize(total.Value)} ({progress.Value}%).";}
        else{progress.Style=ProgressBarStyle.Marquee;status.Text=$"Baixado {FormatSize(received)}. Aguarde enquanto o arquivo é recebido.";}
    }
    static string FormatSize(long bytes)=>$"{bytes/1024d/1024d:0.0} MB";
}

public sealed class CameraCaptureForm : Form
{
    [DllImport("avicap32.dll",CharSet=CharSet.Ansi)] static extern bool capGetDriverDescriptionA(short index,StringBuilder name,int nameLength,StringBuilder version,int versionLength);
    readonly PictureBox preview=new(){Left=18,Top=60,Width=740,Height=420,BorderStyle=BorderStyle.FixedSingle,BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom};readonly ComboBox cameras=new(){Left=18,Top=24,Width=360,DropDownStyle=ComboBoxStyle.DropDownList};readonly object frameLock=new();VideoCapture? capture;CancellationTokenSource? captureCts;byte[]? latestFrame;
    public string? SavedPath {get;private set;}
    public CameraCaptureForm(){Text="Capturar foto";Width=800;Height=650;MinimumSize=new Size(800,650);StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(243,246,249);Font=new Font("Segoe UI",9);preview.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Bottom;Controls.Add(preview);Controls.Add(cameras);var start=new Button{Text="INICIAR WEBCAM",Left=400,Top=20,Width=150,Height=32};var snap=new Button{Text="CAPTURAR FOTO",Left=570,Top=20,Width=170,Height=32,BackColor=Color.FromArgb(37,145,99),ForeColor=Color.White};var status=new Label{Text="A captura usa Media Foundation (moderna) e DirectShow.",Left=20,Top=495,Width=740,Height=28,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};var windowsCamera=new Button{Text="ABRIR CÂMERA DO WINDOWS",Left=20,Top=530,Width=230,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=Color.FromArgb(27,53,78),BackColor=Color.White};var loadPhoto=new Button{Text="CARREGAR FOTO SALVA",Left=265,Top=530,Width=200,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=Color.White,BackColor=Color.FromArgb(27,53,78)};var privacy=new Button{Text="AJUSTES DE PRIVACIDADE",Left=480,Top=530,Width=260,Height=40,FlatStyle=FlatStyle.Flat,ForeColor=Color.FromArgb(27,53,78),BackColor=Color.White};Controls.AddRange([start,snap,status,windowsCamera,loadPhoto,privacy]);for(short i=0;i<10;i++){var n=new StringBuilder(256);var v=new StringBuilder(256);if(capGetDriverDescriptionA(i,n,n.Capacity,v,v.Capacity))cameras.Items.Add(new CameraItem(i,n.ToString()));}if(cameras.Items.Count==0)cameras.Items.Add(new CameraItem(0,"Webcam padrão do Windows"));cameras.SelectedIndex=0;
        privacy.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo("ms-settings:privacy-webcam"){UseShellExecute=true});status.Text="Confira ‘Permitir que aplicativos da área de trabalho acessem sua câmera’ e tente iniciar novamente.";}catch(Exception ex){status.Text="Não foi possível abrir os ajustes de câmera: "+ex.Message;}};
        windowsCamera.Click+=(_,_)=>{try{Process.Start(new ProcessStartInfo("microsoft.windows.camera:"){UseShellExecute=true});status.Text="Tire a foto no aplicativo Câmera do Windows, feche-o e clique em ‘Carregar foto salva’.";}catch(Exception ex){status.Text="Não foi possível abrir a Câmera do Windows: "+ex.Message;}};
        loadPhoto.Click+=(_,_)=>{using var dialog=new OpenFileDialog{Title="Selecione a foto capturada",Filter="Imagens|*.jpg;*.jpeg;*.png;*.bmp"};if(dialog.ShowDialog(this)==DialogResult.OK){SavedPath=dialog.FileName;DialogResult=DialogResult.OK;Close();}};
        start.Click+=(_,_)=>StartCamera(status);snap.Click+=(_,_)=>CapturePhoto(status);FormClosing+=(_,_)=>Disconnect(); }
    void StartCamera(Label status)
    {
        Disconnect();if(cameras.SelectedItem is not CameraItem item){status.Text="Selecione uma webcam.";return;}
        foreach(var api in new[]{VideoCaptureAPIs.MSMF,VideoCaptureAPIs.DSHOW})
        {
            try{var candidate=new VideoCapture();if(candidate.Open(item.Index,api)&&candidate.IsOpened()){candidate.Set(VideoCaptureProperties.FrameWidth,1280);candidate.Set(VideoCaptureProperties.FrameHeight,720);capture=candidate;captureCts=new CancellationTokenSource();latestFrame=null;status.Text=api==VideoCaptureAPIs.MSMF?"Câmera aberta via Media Foundation; aguardando imagem…":"Câmera aberta via DirectShow; aguardando imagem…";StartPreviewLoop(candidate,captureCts.Token,status);return;}candidate.Dispose();}catch{capture?.Dispose();capture=null;}
        }
        status.Text="O Windows não conseguiu abrir a webcam. Feche outros apps que possam estar usando a câmera e tente novamente.";
    }
    void StartPreviewLoop(VideoCapture source,CancellationToken token,Label status)
    {
        _=Task.Run(()=>{using var frame=new Mat();while(!token.IsCancellationRequested){try{if(!source.Read(frame)||frame.Empty()){Thread.Sleep(100);continue;}Cv2.ImEncode(".jpg",frame,out var encoded);lock(frameLock)latestFrame=encoded;if(IsDisposed||!IsHandleCreated)continue;BeginInvoke(new Action(()=>{if(token.IsCancellationRequested||IsDisposed)return;try{using var ms=new MemoryStream(encoded);using var decoded=Image.FromStream(ms);var old=preview.Image;preview.Image=new Bitmap(decoded);old?.Dispose();status.Text="Imagem recebida da webcam. Posicione a pessoa e capture a foto.";}catch{}}));Thread.Sleep(45);}catch(Exception ex){if(!IsDisposed&&IsHandleCreated)try{BeginInvoke(new Action(()=>status.Text="Falha ao receber imagem: "+ex.Message));}catch{}break;}}});
    }
    void CapturePhoto(Label status)
    {
        byte[]? frame;lock(frameLock)frame=latestFrame?.ToArray();if(frame is null||frame.Length==0){MessageBox.Show(this,"A webcam ainda não forneceu uma imagem. Aguarde a prévia ou reinicie a câmera.","Capturar foto",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}var file=Path.Combine(Path.GetTempPath(),"qt-face-"+Guid.NewGuid().ToString("N")+".jpg");File.WriteAllBytes(file,frame);SavedPath=file;DialogResult=DialogResult.OK;Close();
    }
    void Disconnect(){captureCts?.Cancel();captureCts?.Dispose();captureCts=null;if(capture is not null){try{capture.Release();}catch{}capture.Dispose();capture=null;}lock(frameLock)latestFrame=null;}
    sealed record CameraItem(short Index,string Name){public override string ToString()=>Name;}
}
