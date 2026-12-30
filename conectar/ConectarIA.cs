// Conectar IA: liga o site NAORIKY FILTRO DE IA as IAs que a pessoa ja usa neste PC (Claude, Codex, Antigravity).
// So atende o site abaixo, so escuta neste PC, e a IA so le a pergunta e responde: sem comandos, sem arquivos, sem navegador.
// Montar: montar.bat (usa o compilador que ja vem no Windows)
using System; using System.Collections.Generic; using System.Diagnostics; using System.Drawing; using System.IO; using System.Linq; using System.Net; using System.Net.Sockets;
using System.Runtime.InteropServices; using System.Text; using System.Text.RegularExpressions; using System.Threading; using System.Web.Script.Serialization; using System.Windows.Forms; using Microsoft.Win32;
[assembly: System.Reflection.AssemblyTitle("Conectar IA - Naoriky Filtro de IA")]
[assembly: System.Reflection.AssemblyVersion("1.5.0.0")]
class Aviso : Exception { public Aviso(string m) : base(m) { } }
class Pedido { public string Metodo, Caminho, Busca = ""; public Dictionary<string,string> Cab = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase); public byte[] Corpo = new byte[0]; public string C(string n) { string v; return Cab.TryGetValue(n, out v) ? v : ""; } }
static class Programa {
  const string SITE = "https://naoriky-vfx.github.io", PAGINA = SITE + "/naoriky-filtro-de-ia/";
  static int porta = 8791; static readonly object VEZ = new object();
  static readonly string CASA = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), NPM = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"npm\node_modules");
  static readonly string[] IDS = { "pc", "codexpc", "agypc" };
  static readonly Dictionary<string,string> NOMES = new Dictionary<string,string> { {"pc","Claude"}, {"codexpc","Codex"}, {"agypc","Antigravity"} };
  static JavaScriptSerializer Json() { return new JavaScriptSerializer { MaxJsonLength = 40000000 }; }

  // procura so nos lugares onde cada programa se instala: nao varre o disco
  static string Novo(string pasta, string comeco, string resto) {
    try { return Directory.GetDirectories(pasta, comeco).Select(d => resto.Contains("*") ? Meio(d, resto) : Path.Combine(d, resto)).Where(f => f != null && File.Exists(f)).OrderByDescending(File.GetLastWriteTime).FirstOrDefault(); } catch { return null; }
  }
  static string Meio(string d, string resto) { var p = resto.Split('*'); try { return Directory.GetDirectories(Path.Combine(d, p[0])).Select(x => x + p[1]).FirstOrDefault(File.Exists); } catch { return null; } }
  static string NoCaminho(string exe) {
    foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';')) try { if (d.Trim() != "" && File.Exists(Path.Combine(d.Trim(), exe))) return Path.Combine(d.Trim(), exe); } catch { }
    return null;
  }
  static string Casa(string r) { var f = Path.Combine(CASA, r); return File.Exists(f) ? f : null; }
  static string Acha(string ia) {
    string ext = Path.Combine(CASA, @".vscode\extensions");
    if (ia == "pc") return Novo(ext, "anthropic.claude-code-*", @"resources\native-binary\claude.exe") ?? NoCaminho("claude.exe") ?? Casa(@".local\bin\claude.exe") ?? Novo(NPM, "@anthropic-ai", @"claude-code\bin\claude.exe");
    if (ia == "codexpc") return Novo(ext, "openai.chatgpt-*", @"bin\*\codex.exe") ?? NoCaminho("codex.exe");
    if (ia == "agypc") return NoCaminho("agy.exe") ?? Casa(@".gemini\bin\agy.exe");
    return null;
  }

  static string Aspas(string a) {
    if (a != "" && !Regex.IsMatch(a, "[\\s\"]")) return a;
    return "\"" + Regex.Replace(Regex.Replace(a, "(\\\\*)\"", "$1$1\\\""), "(\\\\+)$", "$1$1") + "\"";
  }
  static string erroDaIA;
  static string Roda(string exe, IEnumerable<string> args, string entrada, string pasta) {
    var i = new ProcessStartInfo(exe, string.Join(" ", args.Select(Aspas))) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8, WorkingDirectory = pasta };
    foreach (string k in i.EnvironmentVariables.Keys.Cast<string>().ToList()) if (k.StartsWith("CLAUDE", StringComparison.OrdinalIgnoreCase) || k.StartsWith("ANTHROPIC", StringComparison.OrdinalIgnoreCase) || k.StartsWith("CODEX_THREAD", StringComparison.OrdinalIgnoreCase)) i.EnvironmentVariables.Remove(k);
    // quem usa o Claude com a conta em outra pasta de configuracao
    if (!Directory.Exists(Path.Combine(CASA, ".claude")) || Directory.Exists(Path.Combine(CASA, ".claude-vscode2"))) if (Directory.Exists(Path.Combine(CASA, ".claude-vscode2"))) i.EnvironmentVariables["CLAUDE_CONFIG_DIR"] = Path.Combine(CASA, ".claude-vscode2");
    using (var p = Process.Start(i)) {
      var sai = p.StandardOutput.ReadToEndAsync(); var err = p.StandardError.ReadToEndAsync();
      try { var b = new UTF8Encoding(false).GetBytes(entrada); p.StandardInput.BaseStream.Write(b, 0, b.Length); p.StandardInput.BaseStream.Flush(); p.StandardInput.Close(); } catch (IOException) { }
      if (!p.WaitForExit(150000)) { try { p.Kill(); } catch { } throw new Aviso("A IA demorou demais. Tente de novo."); }
      erroDaIA = err.Wait(3000) ? err.Result : ""; return sai.Wait(3000) ? sai.Result : "";
    }
  }
  static IEnumerable<Dictionary<string,object>> Linhas(string s) {
    foreach (var l in s.Split('\n')) { if (!l.StartsWith("{")) continue; Dictionary<string,object> d = null; try { d = Json().Deserialize<Dictionary<string,object>>(l); } catch { } if (d != null) yield return d; }
  }
  // so letras simples na entrada: acento vai como \u00e7, que toda IA le certo
  static string Simples(object o) { return Regex.Replace(Json().Serialize(o), "[^\\x00-\\x7F]", m => "\\u" + ((int)m.Value[0]).ToString("x4")); }
  static object V(Dictionary<string,object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
  static Dictionary<string,object> D(params object[] p) { var d = new Dictionary<string,object>(); for (int i = 0; i < p.Length; i += 2) d[(string)p[i]] = p[i + 1]; return d; }

  // os modelos que a conta deste PC oferece
  static List<object> Modelos(string ia) {
    var l = new List<object>(); var exe = Acha(ia); if (exe == null) return l;
    if (ia == "pc") { foreach (var k in new[] { "Haiku", "Sonnet", "Opus", "Fable" }) l.Add(D("id", k.ToLowerInvariant(), "n", "Claude " + k)); return l; }
    try {
      var s = Roda(exe, ia == "agypc" ? new[] { "models" } : new[] { "debug", "models" }, "", Path.GetTempPath());
      if (ia == "agypc") { foreach (var x in s.Split('\n')) { var c = x.Trim().Split('\t'); if (c.Length > 1) l.Add(D("id", c[0].Trim(), "n", c[1].Trim())); } return l; }
      foreach (var x in ((System.Collections.IEnumerable)V(Json().Deserialize<Dictionary<string,object>>(s), "models")).Cast<Dictionary<string,object>>()) if ("list".Equals(V(x, "visibility"))) l.Add(D("id", V(x, "slug"), "n", V(x, "display_name") ?? V(x, "slug")));
    } catch { }
    return l;
  }
  static string DoClaude(string exe, string texto, Match img, string regras, string pasta, string modelo, bool web) {
    var c = new List<object>();
    if (img != null) c.Add(D("type", "image", "source", D("type", "base64", "media_type", img.Groups[1].Value, "data", img.Groups[2].Value)));
    c.Add(D("type", "text", "text", texto));
    var s = Roda(exe, new[] { "-p", "--model", modelo == "" ? "haiku" : modelo, "--input-format", "stream-json", "--output-format", "stream-json", "--verbose", "--tools", web ? "WebSearch" : "", "--allowedTools", web ? "WebSearch" : "", "--strict-mcp-config", "--setting-sources", "", "--no-session-persistence", "--system-prompt", regras },
      Simples(D("type", "user", "message", D("role", "user", "content", c))) + "\n", pasta);
    var f = Linhas(s).LastOrDefault(x => "result".Equals(V(x, "type")));
    if (f == null) return null;
    if (true.Equals(V(f, "is_error"))) { erroDaIA = V(f, "result") as string ?? erroDaIA; return null; }
    return V(f, "result") as string;
  }
  // desliga tudo que age: comando, navegador, tela, plugins
  static readonly string[] SEM = "shell_tool unified_exec apps browser_use browser_use_external in_app_browser computer_use hooks plugins remote_plugin multi_agent image_generation goals skill_mcp_dependency_install tool_suggest view_image".Split(' ');
  static string DoCodex(string exe, string texto, Match img, string regras, string pasta, string modelo, bool web) {
    if (modelo == "") modelo = Modelos("codexpc").Select(x => V((Dictionary<string,object>)x, "id") as string).FirstOrDefault(x => Regex.IsMatch(x, "luna|mini")) ?? "";
    var sai = Path.Combine(pasta, "resposta.txt");
    var a = new List<string> { "exec", "--sandbox", "read-only", "--ephemeral", "--ignore-user-config", "--ignore-rules", "--skip-git-repo-check", "--web-search", web ? "live" : "disabled", "--no-subagents", "--effort", "low", "--color", "never", "-o", sai };
    foreach (var x in SEM) { a.Add("--disable"); a.Add(x); }
    if (modelo != "") { a.Add("--model"); a.Add(modelo); }
    if (img != null) { var f = Path.Combine(pasta, "print." + img.Groups[1].Value.Split('/')[1]); File.WriteAllBytes(f, Convert.FromBase64String(img.Groups[2].Value)); a.Add("--image"); a.Add(f); }
    a.Add("-"); Roda(exe, a, regras + "\n\n" + texto, pasta);
    return File.Exists(sai) ? File.ReadAllText(sai, Encoding.UTF8) : null;
  }
  static string DoAgy(string exe, string texto, Match img, string regras, string pasta, string modelo, bool web) {
    if (img != null) throw new Aviso("O Antigravity não lê print por aqui. Escolha outra IA em Configurar IA.");
    var t = Path.Combine(pasta, "trava.json");
    File.WriteAllText(t, Json().Serialize(D("agentMode", "", "toolPermission", "strict", "enableTerminalSandbox", true, "permissions", D("allow", web ? new[] { "search_web(*)" } : new string[0], "ask", new string[0], "deny", new[] { "read_file(*)", "write_file(*)", "read_url(*)", "execute_url(*)", "command(*)", "mcp(*)" }))), new UTF8Encoding(false));
    var s = Roda(exe, new[] { "--settings", t, "--mode", "plan", "--sandbox", "--disable-slash-commands", "--input-format", "stream-json", "--output-format", "stream-json", "--model", modelo == "" ? "gemini-4-hydrogen-low" : modelo },
      Simples(D("event", "user", "message", D("content", regras + "\n\n" + texto))) + "\n", pasta);
    foreach (var x in Linhas(s).Reverse()) { var d = V(x, "result") as Dictionary<string,object> ?? x; var r = V(d, "response") as string ?? V(d, "result") as string; if (!string.IsNullOrEmpty(r)) return r; }
    return null;
  }
  static string Corta(string s, int n) { return s.Length > n ? s.Substring(0, n) : s; }
  // o Antigravity da o link embrulhado pelo Google: pega o endereco verdadeiro, sem abrir a pagina
  static string Destino(string u) {
    try {
      ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; var q = (HttpWebRequest)WebRequest.Create(u); q.AllowAutoRedirect = false; q.Timeout = 8000;
      using (var r = q.GetResponse()) { var l = r.Headers["Location"] ?? ""; return Regex.IsMatch(l, "\\Ahttps?://[^\\s\"\\\\]+\\z") ? l : u; }
    } catch { return u; }
  }
  static object Pergunta(Dictionary<string,object> d) {
    var ia = V(d, "ia") as string ?? "pc"; if (!IDS.Contains(ia)) throw new Aviso("Escolha uma IA em Configurar IA.");
    // so a busca na internet, e so quando a pessoa pede video; o resto continua desligado
    bool web = true.Equals(V(d, "web")); var modelo = V(d, "modelo") as string ?? ""; if (modelo != "" && !Regex.IsMatch(modelo, @"\A[a-z0-9][a-z0-9._-]{1,60}\z")) throw new Aviso("Escolha o modelo em Configurar IA.");
    var exe = Acha(ia); if (exe == null) throw new Aviso("Não achei o " + NOMES[ia] + " neste PC.");
    Match img = null; var b = V(d, "imagem") as string;
    if (!string.IsNullOrEmpty(b)) { img = Regex.Match(b, "^data:(image/(?:png|jpeg|webp|gif));base64,([A-Za-z0-9+/=]+)$"); if (!img.Success) throw new Aviso("Essa imagem não abriu. Use PNG ou JPG."); }
    string texto = Corta(V(d, "texto") as string ?? "", 30000), regras = Corta(V(d, "regras") as string ?? "", 12000), s;
    // pasta vazia e temporaria: a IA nao comeca dentro de nenhum projeto
    var pasta = Path.Combine(Path.GetTempPath(), "filtro-ia-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(pasta);
    try { erroDaIA = ""; s = ia == "pc" ? DoClaude(exe, texto, img, regras, pasta, modelo, web) : ia == "codexpc" ? DoCodex(exe, texto, img, regras, pasta, modelo, web) : DoAgy(exe, texto, img, regras, pasta, modelo, web); }
    finally { try { Directory.Delete(pasta, true); } catch { } }
    if (string.IsNullOrEmpty(s)) throw new Aviso(Regex.IsMatch(erroDaIA ?? "", "limit|quota", RegexOptions.IgnoreCase) ? "O limite de uso do " + NOMES[ia] + " acabou por agora." : "O " + NOMES[ia] + " não respondeu. Veja se ele está conectado na sua conta ou troque o modelo em Configurar IA.");
    if (web) s = Regex.Replace(s, @"https://vertexaisearch\.cloud\.google\.com/grounding-api-redirect/[\w=-]+", x => Destino(x.Value));
    var m = Regex.Match(s, @"\{.*\}", RegexOptions.Singleline); object r = null;
    try { if (m.Success) r = Json().DeserializeObject(m.Value); } catch { }
    if (r == null) throw new Aviso("O " + NOMES[ia] + " respondeu fora do formato. Tente de novo.");
    return r;
  }

  static Pedido Le(Stream s) {
    var cab = new List<byte>(); int c;
    while ((c = s.ReadByte()) >= 0) { cab.Add((byte)c); int n = cab.Count; if (n > 32768) return null; if (n > 3 && cab[n - 1] == 10 && cab[n - 2] == 13 && cab[n - 3] == 10) break; }
    var l = Encoding.ASCII.GetString(cab.ToArray()).Split(new[] { "\r\n" }, StringSplitOptions.None); var p0 = l[0].Split(' '); if (p0.Length < 3) return null;
    var p = new Pedido { Metodo = p0[0], Caminho = p0[1].Split('?')[0], Busca = p0[1].Contains('?') ? p0[1].Substring(p0[1].IndexOf('?') + 1) : "" };
    foreach (var x in l.Skip(1)) { int i = x.IndexOf(':'); if (i > 0) p.Cab[x.Substring(0, i).Trim()] = x.Substring(i + 1).Trim(); }
    int t; int.TryParse(p.C("Content-Length"), out t); if (t < 0 || t > 15000000) { p.Metodo = "GRANDE"; return p; }
    p.Corpo = new byte[t]; int lido = 0; while (lido < t) { int q = s.Read(p.Corpo, lido, t - lido); if (q <= 0) return null; lido += q; }
    return p;
  }
  static void Manda(Stream s, string estado, string corpo, params string[] cab) {
    var b = Encoding.UTF8.GetBytes(corpo);
    var h = Encoding.ASCII.GetBytes("HTTP/1.1 " + estado + "\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n" + string.Join("", cab.Select(x => x + "\r\n")) + "\r\n");
    s.Write(h, 0, h.Length); s.Write(b, 0, b.Length); s.Flush();
  }
  // busca publica de modelos nestes sites, uma por clique da pessoa; nenhum outro endereco e aceito
  static readonly string[][] LE = {
    new[] { "GET", @"^https://modelscope\.cn/openapi/v1/models\?" },
    new[] { "GET", @"^https://arcenciel\.io/api/models/search\?" },
    new[] { "GET", @"^https://civarchive\.com/api/search\?" },
    new[] { "PUT", @"^https://www\.modelscope\.cn/api/v1/dolphin/skills$" },
    new[] { "GET", @"^https://www\.sandbase\.ai/(catalog-data\?view=skills|lab/data/prompts/[a-z0-9-]+\.json)$" },
    new[] { "GET", @"^https://api\.pixai\.art/v2/(artwork|generation-model)/search\?" },
    new[] { "GET", @"^https://www\.meigen\.ai/api/images\?" },
    new[] { "GET", @"^https://www\.atlascloud\.ai/prompts-hub/prompt-data/[a-z0-9.-]+/en$" },
    new[] { "GET", @"^https://prompthero\.com/[a-z0-9-]+-prompts$" },
    new[] { "GET", @"^https://www\.promptspace\.in/search\?q=" },
    new[] { "GET", @"^https://www\.feedough\.com/(claude-skills|ai-image-prompt-library)/$" },
    new[] { "GET", @"^https://ulazai\.com/directory/$" },
    new[] { "GET", @"^https://maxvideoai\.com/examples$" },
    new[] { "GET", @"^https://seedancelib\.com/$" },
    new[] { "GET", @"^https://vivideo\.ai/(skills|examples)$" },
    new[] { "GET", @"^https://www\.runcomfy\.com/(skills|api/workflow-search/en)$" },
    new[] { "GET", @"^https://comfy\.icu/explore\?q=" },
    new[] { "GET", @"^https://comfyui-wiki\.com/en/workflows$" },
    new[] { "POST", @"^https://www\.runninghub\.ai/api/webapp/list$" },
    new[] { "GET", @"^https://opencsg\.com/api/v1/models\?" },
    new[] { "POST", @"^https://wisemodel\.cn/project/api/v1/queryprojectlist$" },
    new[] { "POST", @"^https://voice-models\.com/fetch_data\.php$" },
    new[] { "GET", @"^https://lmstudio\.ai/models$" },
    new[] { "GET", @"^https://sourceforge\.net/directory/\?q=" },
    new[] { "GET", @"^https://gitcode\.com/search\?q=" } };
  static string Baixa(string u, string metodo, string corpo) {
    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
    var q = (HttpWebRequest)WebRequest.Create(u); q.AllowAutoRedirect = false; q.Timeout = q.ReadWriteTimeout = 20000; q.UserAgent = "filtro-de-ia"; q.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
    q.Method = metodo;
    if (corpo != "") { var b = Encoding.UTF8.GetBytes(corpo); q.ContentType = corpo[0] == '{' ? "application/json" : "application/x-www-form-urlencoded"; q.ContentLength = b.Length; using (var w = q.GetRequestStream()) w.Write(b, 0, b.Length); }
    using (var r = (HttpWebResponse)q.GetResponse()) { if (r.StatusCode != HttpStatusCode.OK) return null; using (var l = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) { var b = new char[12000000]; int n = l.ReadBlock(b, 0, b.Length); return new string(b, 0, n); } }
  }
  // ===== busca no PC: so comeca depois que a pessoa escolhe a pasta na janela do Windows; le nomes e tamanhos, nunca o conteudo =====
  [StructLayout(LayoutKind.Sequential, Pack = 4, CharSet = CharSet.Unicode)] struct Item { public uint atr; public long c, a, g; public uint altoT, baixoT, marca, r1; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nome; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)] public string curto; }
  [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr FindFirstFileExW(string f, int info, out Item i, int op, IntPtr x, int extra);
  [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool FindNextFileW(IntPtr h, out Item i);
  [DllImport("kernel32")] static extern bool FindClose(IntPtr h);
  [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr CreateFileW(string f, uint acesso, uint junto, IntPtr s, uint abre, uint op, IntPtr m);
  [DllImport("kernel32")] static extern bool GetFileSizeEx(IntPtr h, out long t);
  [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern uint GetFinalPathNameByHandleW(IntPtr h, StringBuilder s, uint n, uint op);
  [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
  static readonly IntPtr NADA = new IntPtr(-1);
  static readonly Regex PESO = new Regex(@"\.(safetensors|gguf|ckpt|pt|pth|bin|sft)$", RegexOptions.IgnoreCase), PULA = new Regex(@"^(node_modules|\.git|__pycache__|python_embeded|python_embedded|site-packages|venv|\.venv|winsxs|\$recycle\.bin|system volume information)$", RegexOptions.IgnoreCase);
  static string Longo(string p) { return p.StartsWith(@"\\?\") ? p : p.StartsWith(@"\\") ? @"\\?\UNC\" + p.Substring(2) : @"\\?\" + p; }
  class Busca {
    public volatile bool Fim, Para; public long Vistos; public double Feito; public readonly List<object[]> L = new List<object[]>(); string raiz; readonly List<string> links = new List<string>();
    static bool Dentro(string p, string de) { return (p + "\\").StartsWith(de.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }
    public void Comeca(string pasta) {
      raiz = Alvo(Longo(pasta)) ?? Longo(pasta); var partes = pasta.TrimEnd('\\').Split('\\'); int m = Array.FindLastIndex(partes, x => x.Equals("models", StringComparison.OrdinalIgnoreCase));
      // escolheu uma pasta de dentro de models: manda o caminho a partir dela, para saber se e lora, vae...
      try { Anda(raiz, string.Join("/", partes.Skip(m > 0 ? m - 1 : partes.Length - 1)), 0, 100); } catch { } Fim = true;
    }
    void Poe(string c, long b) { lock (L) L.Add(new object[] { c, b }); }
    void Anda(string d, string cam, int fundo, double fatia) {
      if (Para) return;
      var subs = new List<string[]>(); Item i; bool plugins = cam.EndsWith("custom_nodes", StringComparison.OrdinalIgnoreCase); string b = d.TrimEnd('\\') + "\\";
      var h = FindFirstFileExW(b + "*", 1, out i, 0, IntPtr.Zero, 2);
      if (h != NADA) try { do {
        if (i.nome == "." || i.nome == "..") continue; Vistos++;
        bool pasta = (i.atr & 16) != 0, link = (i.atr & 1024) != 0 && (i.marca == 0xA000000C || i.marca == 0xA0000003);
        if (pasta) {
          if (plugins) { Poe(cam + "/" + i.nome + "/_", 0); continue; }
          if (PULA.IsMatch(i.nome) || fundo > 100) continue; string alvo = b + i.nome;
          // atalho de pasta: segue uma vez so, e nunca para onde ja vai passar
          if (link) { alvo = Alvo(alvo); if (alvo == null || Dentro(alvo, raiz) || Dentro(raiz, alvo) || links.Any(x => Dentro(alvo, x))) continue; links.Add(alvo); }
          subs.Add(new[] { alvo, cam + "/" + i.nome });
        } else if (PESO.IsMatch(i.nome)) { long t = link ? Tamanho(b + i.nome) : ((long)i.altoT << 32) | i.baixoT; if (t >= 5000000) Poe(cam + "/" + i.nome, t); }
      } while (!Para && FindNextFileW(h, out i)); } finally { FindClose(h); }
      if (subs.Count == 0) Feito += fatia; foreach (var s in subs) Anda(s[0], s[1], fundo + 1, fatia / subs.Count);
    }
    static IntPtr Abre(string p) { return CreateFileW(p, 0, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero); }
    static string Alvo(string p) { var h = Abre(p); if (h == NADA) return null; try { var s = new StringBuilder(33000); return GetFinalPathNameByHandleW(h, s, 32900, 0) == 0 ? null : s.ToString(); } finally { CloseHandle(h); } }
    static long Tamanho(string p) { var h = Abre(p); if (h == NADA) return 0; try { long t; return GetFileSizeEx(h, out t) ? t : 0; } finally { CloseHandle(h); } }
  }
  delegate bool CadaJanela(IntPtr h, IntPtr x);
  [DllImport("user32")] static extern bool EnumThreadWindows(uint fio, CadaJanela f, IntPtr x);
  [DllImport("kernel32")] static extern uint GetCurrentThreadId();
  [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
  [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int l, int a, uint op);
  [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
  static Busca busca; static readonly object JANELA = new object();
  static string pastaDeTeste; // so pela linha de comando: Conectar-IA.exe <porta> <pasta>
  static string Escolhe() {
    if (pastaDeTeste != null) return pastaDeTeste;
    string r = "";
    var t = new Thread(() => { using (var dono = new Form { TopMost = true, ShowInTaskbar = false, FormBorderStyle = FormBorderStyle.None, Size = new Size(1, 1), Opacity = 0, StartPosition = FormStartPosition.CenterScreen, Icon = Icone() }) using (var f = new FolderBrowserDialog { Description = "ESCOLHA O DISCO OU A PASTA PARA BUSCAR", RootFolder = Environment.SpecialFolder.MyComputer, ShowNewFolderButton = false }) {
      dono.Show(); dono.Activate();
      // a janela do Windows nasce atras do navegador: traz para a frente
      uint fio = GetCurrentThreadId();
      new Thread(() => { for (int n = 0; n < 60; n++) { Thread.Sleep(50); IntPtr j = IntPtr.Zero; EnumThreadWindows(fio, (h, x) => { var c = new StringBuilder(20); GetClassName(h, c, 20); if (c.ToString() == "#32770" && IsWindowVisible(h)) j = h; return true; }, IntPtr.Zero);
        if (j != IntPtr.Zero) { SetWindowPos(j, NADA, 0, 0, 0, 0, 0x43); SetForegroundWindow(j); if (n > 8) return; } } }) { IsBackground = true }.Start();
      if (f.ShowDialog(dono) == DialogResult.OK) r = f.SelectedPath; } });
    t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); return r;
  }
  static void Pasta(Stream s, Pedido p, string[] cors) {
    if (p.Metodo == "GET") { var b = busca; if (b == null) { Manda(s, "404 Not Found", "{}", cors); return; }
      bool fim = b.Fim; string l = "[]"; int n; lock (b.L) { n = b.L.Count; if (fim) l = Json().Serialize(b.L); }
      Manda(s, "200 OK", "{\"fim\":" + (fim ? "true" : "false") + ",\"vistos\":" + b.Vistos + ",\"achados\":" + n + ",\"feito\":" + (int)Math.Min(99, b.Feito) + ",\"l\":" + l + "}", cors); return; }
    if (!Monitor.TryEnter(JANELA)) { Manda(s, "409 Conflict", "{}", cors); return; }
    try { var e = Escolhe(); if (e != "") { if (busca != null) busca.Para = true; var nova = new Busca(); busca = nova; new Thread(() => nova.Comeca(e), 16000000) { IsBackground = true, Priority = ThreadPriority.BelowNormal }.Start(); }
      Manda(s, "200 OK", e != "" ? "{\"ok\":true}" : "{\"ok\":false}", cors); } finally { Monitor.Exit(JANELA); }
  }
  static void Atende(TcpClient t) {
    try { using (t) using (var s = t.GetStream()) {
      s.ReadTimeout = 20000; var p = Le(s); if (p == null) return;
      string host = p.C("Host"), o = p.C("Origin"), meu = "http://" + host;
      if (host != "127.0.0.1:" + porta && host != "localhost:" + porta) { Manda(s, "403 Forbidden", "{}"); return; }
      if (p.Metodo == "GET" && p.Caminho == "/") { Manda(s, "302 Found", "{}", "Location: " + PAGINA); return; }
      // so o site pode falar: outro site aberto no navegador nao le nem gasta a cota da pessoa
      bool site = o == SITE; if (!site && o != meu && !(o == "" && p.Metodo == "GET")) { Manda(s, "403 Forbidden", "{}"); return; }
      var cors = site ? new[] { "Access-Control-Allow-Origin: " + SITE, "Vary: Origin" } : new string[0];
      if (p.Metodo == "GRANDE") { Manda(s, "413 Payload Too Large", "{\"erro\":\"Imagem grande demais.\"}", cors); return; }
      if (p.Metodo == "OPTIONS" && site) { Manda(s, "204 No Content", "", cors.Concat(new[] { "Access-Control-Allow-Methods: GET, POST", "Access-Control-Allow-Headers: Content-Type", "Access-Control-Allow-Private-Network: true" }).ToArray()); return; }
      if (p.Metodo == "GET" && p.Caminho == "/ias") { Manda(s, "200 OK", Json().Serialize(IDS.Where(k => Acha(k) != null).Select(k => D("id", k, "n", NOMES[k])).ToList()), cors); return; }
      if (p.Metodo == "GET" && p.Caminho == "/modelos" && p.Busca.StartsWith("ia=") && IDS.Contains(p.Busca.Substring(3))) { List<object> ms; lock (VEZ) ms = Modelos(p.Busca.Substring(3)); Manda(s, "200 OK", Json().Serialize(ms), cors); return; }
      if (p.Metodo == "GET" && p.Caminho == "/ler") {
        if (p.Busca == "") { Manda(s, "200 OK", "{\"ler\":5}", cors); return; }
        int ic = p.Busca.IndexOf("&c="); string x = p.Busca.StartsWith("u=") ? Uri.UnescapeDataString(ic < 0 ? p.Busca.Substring(2) : p.Busca.Substring(2, ic - 2)) : "", co = ic < 0 ? "" : Uri.UnescapeDataString(p.Busca.Substring(ic + 3)), lido = null;
        var re = LE.FirstOrDefault(k => Regex.IsMatch(x, k[1]));
        if (re == null || Regex.IsMatch(x, @"[\s#]") || co.Length > 4000 || (co != "") != (re[0] != "GET")) { Manda(s, "403 Forbidden", "{}", cors); return; }
        try { lido = Baixa(x, re[0], co); } catch { }
        Manda(s, lido == null ? "502 Bad Gateway" : "200 OK", lido ?? "{}", cors); return;
      }
      if (p.Caminho == "/pasta" && (p.Metodo == "GET" || p.Metodo == "POST")) { Pasta(s, p, cors); return; }
      if (p.Metodo == "POST" && p.Caminho == "/atualizar") { Manda(s, "200 OK", "{}", cors); new Thread(Renova) { IsBackground = true }.Start(); return; }
      if (p.Metodo != "POST" || p.Caminho != "/claude") { Manda(s, "403 Forbidden", "{}", cors); return; }
      object r;
      try { lock (VEZ) r = Pergunta(Json().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(p.Corpo))); }
      catch (Aviso x) { r = D("erro", x.Message); } catch { r = D("erro", "Não deu certo ler a resposta. Tente de novo."); }
      Manda(s, "200 OK", Json().Serialize(r), cors);
    } } catch { }
  }

  // ===== atualizacao: olha no site do proprio programa se saiu versao nova; so troca se o arquivo baixado conferir com o codigo publicado =====
  static string origem = PAGINA; static readonly object TROCA = new object(); static TcpListener ouvido; static SynchronizationContext tela;
  static byte[] Busca1(string arq) {
    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
    var q = (HttpWebRequest)WebRequest.Create(origem + arq + "?v=" + DateTime.UtcNow.Ticks); q.AllowAutoRedirect = false; q.Timeout = q.ReadWriteTimeout = 30000; q.UserAgent = "conectar-ia";
    using (var r = (HttpWebResponse)q.GetResponse()) { if (r.StatusCode != HttpStatusCode.OK) return null; using (var s = r.GetResponseStream()) using (var m = new MemoryStream()) { var b = new byte[65536]; int n; while ((n = s.Read(b, 0, b.Length)) > 0) { m.Write(b, 0, n); if (m.Length > 20000000) return null; } return m.ToArray(); } }
  }
  static void Renova() {
    if (!Monitor.TryEnter(TROCA)) return;
    try {
      var j = Busca1("versao.json"); if (j == null) return; var d = Json().Deserialize<Dictionary<string,object>>(Encoding.UTF8.GetString(j));
      var nova = new Version(V(d, "versao") as string); if (nova <= System.Reflection.Assembly.GetExecutingAssembly().GetName().Version) return;
      var e = Busca1("Conectar-IA.exe"); if (e == null) return;
      using (var h = System.Security.Cryptography.SHA256.Create()) if (!BitConverter.ToString(h.ComputeHash(e)).Replace("-", "").Equals(V(d, "sha256") as string, StringComparison.OrdinalIgnoreCase)) return;
      string c = Copia(), n = c + ".novo", v = c + ".velho"; Directory.CreateDirectory(Path.GetDirectoryName(c)); File.WriteAllBytes(n, e);
      if (new Version(FileVersionInfo.GetVersionInfo(n).FileVersion) != nova) { File.Delete(n); return; }
      lock (VEZ) { // espera a IA terminar de responder
        while (busca != null && !busca.Fim) Thread.Sleep(500);
        if (File.Exists(v)) File.Delete(v); bool tinha = File.Exists(c); if (tinha) File.Move(c, v);
        try { File.Move(n, c); ouvido.Stop(); Process.Start(new ProcessStartInfo(c, porta + (origem == PAGINA ? "" : " \"\" " + origem)) { UseShellExecute = false }); }
        catch { if (tinha) { if (File.Exists(c)) File.Delete(c); File.Move(v, c); } try { ouvido.Start(); } catch { } return; }
        tela.Post(_ => Application.Exit(), null); Thread.Sleep(3000);
      }
    } catch { } finally { Monitor.Exit(TROCA); }
  }
  // abriu uma versao mais nova: fecha a antiga e troca a copia, sem perguntar
  static void Atualiza() {
    try {
      string eu = Application.ExecutablePath, c = Copia(); if (!File.Exists(c) || string.Equals(eu, c, StringComparison.OrdinalIgnoreCase)) return;
      if (new Version(FileVersionInfo.GetVersionInfo(c).FileVersion) >= new Version(FileVersionInfo.GetVersionInfo(eu).FileVersion)) return;
      int meu = Process.GetCurrentProcess().Id;
      foreach (var p in Process.GetProcesses().Where(x => x.Id != meu && Regex.IsMatch(x.ProcessName, "^" + Regex.Escape(Nome()) + @"( ?\(\d+\))?$"))) try { p.Kill(); p.WaitForExit(5000); } catch { }
      File.Copy(eu, c, true);
    } catch { }
  }
  // a copia fica numa pasta fixa: se a pessoa apagar o arquivo baixado, ele continua ligando com o Windows
  const string CHAVE = @"Software\Microsoft\Windows\CurrentVersion\Run";
  static string Nome() { return "Conectar-IA" + (porta == 8791 ? "" : "-" + porta); }
  static string Copia() { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Nome(), "Conectar-IA.exe"); }
  static bool NoWindows() { try { using (var k = Registry.CurrentUser.OpenSubKey(CHAVE)) return k != null && k.GetValue(Nome()) != null; } catch { return false; } }
  static void LigaComWindows(bool sim) {
    try { using (var k = Registry.CurrentUser.CreateSubKey(CHAVE)) if (sim) { Guarda(); k.SetValue(Nome(), "\"" + Copia() + "\""); } else k.DeleteValue(Nome(), false); }
    catch { MessageBox.Show("O Windows não deixou mudar. Abra o Conectar IA quando for usar o site.", "Conectar IA"); }
  }
  static void Guarda() {
    if (string.Equals(Application.ExecutablePath, Copia(), StringComparison.OrdinalIgnoreCase)) return;
    Directory.CreateDirectory(Path.GetDirectoryName(Copia())); File.Copy(Application.ExecutablePath, Copia(), true);
  }
  // so na primeira vez aparece uma janela; depois do PRONTO, ele vive em segundo plano
  static void Primeira() {
    var tem = IDS.Where(k => Acha(k) != null).Select(k => NOMES[k].ToUpper()).ToList(); bool ha = tem.Count > 0; Color ciano = Color.FromArgb(41, 215, 255), fundo = Color.FromArgb(3, 6, 13);
    var f = new Form { Text = "CONECTAR IA", Icon = Icone(), AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new Size(440, 236), FormBorderStyle = FormBorderStyle.FixedSingle, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, BackColor = fundo, ForeColor = Color.FromArgb(226, 236, 250) };
    Action<string,int,int,float,Color> txt = (t, y, h, tam, cor) => f.Controls.Add(new Label { Text = t, Location = new Point(26, y), Size = new Size(390, h), Font = new Font("Segoe UI Semibold", tam), ForeColor = cor, UseMnemonic = false });
    txt(ha ? "LIGADO" : "NENHUMA IA ENCONTRADA", 20, 40, 18f, ha ? ciano : Color.FromArgb(255, 190, 92));
    txt(ha ? string.Join(", ", tem) : "INSTALE O CLAUDE, O CODEX OU O ANTIGRAVITY.", 64, 26, 11f, f.ForeColor);
    txt("FICA NO ÍCONE PERTO DO RELÓGIO.", 94, 22, 9f, Color.FromArgb(150, 170, 200));
    var c = new CheckBox { Text = "LIGAR COM O WINDOWS", Checked = true, Location = new Point(28, 128), Size = new Size(380, 28), Font = new Font("Segoe UI Semibold", 10f) };
    var b = new Button { Text = "PRONTO", Location = new Point(26, 172), Size = new Size(388, 44), FlatStyle = FlatStyle.Flat, BackColor = ciano, ForeColor = fundo, Font = new Font("Segoe UI Semibold", 11f), Cursor = Cursors.Hand };
    b.FlatAppearance.BorderSize = 0; b.Click += (s, e) => { try { Guarda(); } catch { } LigaComWindows(c.Checked); f.Close(); };
    f.Controls.Add(c); f.Controls.Add(b); f.AcceptButton = b; f.ActiveControl = b; f.Show(); f.Activate();
  }
  static Icon Icone() {
    using (var b = new Bitmap(32, 32)) { using (var g = Graphics.FromImage(b)) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      g.FillEllipse(new SolidBrush(Color.FromArgb(3, 6, 13)), 0, 0, 31, 31); g.DrawEllipse(new Pen(Color.FromArgb(41, 215, 255), 4), 3, 3, 25, 25); g.FillEllipse(new SolidBrush(Color.FromArgb(168, 85, 247)), 11, 11, 10, 10); }
      return Icon.FromHandle(b.GetHicon()); }
  }

  [STAThread] static void Main(string[] a) {
    if (a.Length > 0) int.TryParse(a[0], out porta); if (a.Length > 1 && a[1] != "") pastaDeTeste = a[1]; if (porta != 8791 && a.Length > 2) origem = a[2];
    Application.EnableVisualStyles(); Atualiza();
    var l = new TcpListener(IPAddress.Loopback, porta); l.ExclusiveAddressUse = true;
    // depois de se atualizar, a versao antiga leva um instante para largar a porta
    for (int vez = 0; ; vez++) try { l.Start(); break; } catch (SocketException) { if (!File.Exists(Copia() + ".velho") || vez > 20) return; Thread.Sleep(500); }
    ouvido = l; tela = new WindowsFormsSynchronizationContext(); try { File.Delete(Copia() + ".velho"); } catch { }
    new Thread(() => { Thread.Sleep(20000); while (true) { Renova(); Thread.Sleep(6 * 3600 * 1000); } }) { IsBackground = true }.Start();
    new Thread(() => { while (true) { TcpClient c; try { c = l.AcceptTcpClient(); } catch { Thread.Sleep(500); continue; } ThreadPool.QueueUserWorkItem(_ => Atende(c)); } }) { IsBackground = true }.Start();
    // sem janela: fica so no icone perto do relogio, para nao atrapalhar quem esta usando o PC
    var menu = new ContextMenuStrip();
    menu.Items.Add("ABRIR O SITE", null, (s, e) => { try { Process.Start(PAGINA); } catch { } });
    var auto = new ToolStripMenuItem("LIGAR COM O WINDOWS") { CheckOnClick = true };
    auto.Click += (s, e) => LigaComWindows(auto.Checked); menu.Opening += (s, e) => auto.Checked = NoWindows(); menu.Items.Add(auto);
    menu.Items.Add("DESLIGAR", null, (s, e) => Application.Exit());
    using (var n = new NotifyIcon { Icon = Icone(), Text = "CONECTAR IA: LIGADO", ContextMenuStrip = menu, Visible = true }) { if (!File.Exists(Copia())) Primeira(); Application.Run(); n.Visible = false; }
    l.Stop();
  }
}
