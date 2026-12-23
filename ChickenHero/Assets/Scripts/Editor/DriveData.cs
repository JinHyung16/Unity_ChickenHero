using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace ChickenHero.Sheet
{
    public class DriveData : EditorWindow
    {
        private const string PrefUrl = "ChickenHero.Sheet.RootUrl", PrefId = "ChickenHero.Sheet.ClientId", PrefSecret = "ChickenHero.Sheet.ClientSecret";
        private const string DefaultUrl = "https://drive.google.com/drive/folders/1gVrPdWpT9gFrP62CkvMjuTn0bjN2M2Ad";
        private const string DefaultId = "956973574216-nhvdahdc860p3ok38bi0fnvfruhreum7.apps.googleusercontent.com";
        private const string Api = "https://www.googleapis.com/drive/v3/files";
        private const string Sheet = "application/vnd.google-apps.spreadsheet", Folder = "application/vnd.google-apps.folder";
        private static string SeedDir => Path.Combine(Application.dataPath, "../GameData_Seed");
        private static string JsonDir => Path.Combine(Application.dataPath, "Resources/GameData");

        private static string Url => EditorPrefs.GetString(PrefUrl, DefaultUrl);
        private static string Id => EditorPrefs.GetString(PrefId, DefaultId);
        private static string Secret => EditorPrefs.GetString(PrefSecret, "");

        [MenuItem("Tools/GameData/Google Sheet Settings")]
        public static void Open() => GetWindow<DriveData>("Google Sheet").Show();

        private void OnGUI()
        {
            Field("Drive 폴더 URL", PrefUrl, Url, false);
            Field("Client ID (데스크톱 앱 유형)", PrefId, Id, false);
            Field("Client Secret (이 PC에만 저장)", PrefSecret, Secret, true);
            EditorGUILayout.LabelField(SheetOAuthTokenStore.HasRefreshToken() ? "인증됨. Ctrl+G 로 받는다" : "인증 필요");
            if (GUILayout.Button("인증") && Secret.Length > 0) Authorize();
        }

        private async void Authorize()
        {
            try { await SheetOAuthAuthenticator.AuthorizeAsync(Id, Secret); Debug.Log("[DataGen] 인증 완료. Ctrl+G"); }
            catch (Exception e) { Debug.LogError($"[DataGen] 인증 실패: {e.Message}"); }
            Repaint();
        }

        private static void Field(string label, string key, string value, bool masked)
        {
            EditorGUILayout.LabelField(label);
            string next = masked ? EditorGUILayout.PasswordField(value) : EditorGUILayout.TextField(value);
            if (next != value) EditorPrefs.SetString(key, next);
        }

        [MenuItem("Tools/GameData/Generate %g")]
        public static async void Generate()
        {
            try
            {
                if (!SheetOAuthTokenStore.HasRefreshToken()) throw new Exception("Tools/GameData/Google Sheet Settings 에서 먼저 인증한다");
                string token = await SheetOAuthAuthenticator.EnsureAccessTokenAsync(Id, Secret);
                Match root = Regex.Match(Url, @"/folders/([A-Za-z0-9_-]+)");
                if (!root.Success) throw new Exception("Drive 폴더 URL이 아니다");
                string rootId = root.Groups[1].Value;

                var folders = await List($"name='GameData' and '{rootId}' in parents and mimeType='{Folder}'", token);
                string folder = folders.Length > 0 ? folders[0].id
                    : JsonUtility.FromJson<DriveFile>(await Send("POST", Api, token,
                        $"{{\"name\":\"GameData\",\"mimeType\":\"{Folder}\",\"parents\":[\"{rootId}\"]}}", "application/json")).id;

                var domains = new Dictionary<string, string>();
                foreach (var f in await List($"'{folder}' in parents and mimeType='{Folder}'", token)) domains[f.name] = f.id;
                foreach (string seed in Seeds())
                {
                    string domain = Path.GetFileName(Path.GetDirectoryName(seed)), name = Path.GetFileNameWithoutExtension(seed);
                    if (!domains.TryGetValue(domain, out string parent))
                        domains[domain] = parent = JsonUtility.FromJson<DriveFile>(await Send("POST", Api, token,
                            $"{{\"name\":\"{domain}\",\"mimeType\":\"{Folder}\",\"parents\":[\"{folder}\"]}}", "application/json")).id;
                    if ((await List($"'{parent}' in parents and name='{name}' and mimeType='{Sheet}'", token)).Length > 0) continue;
                    const string b = "chickenboundary";
                    string body = $"--{b}\r\nContent-Type: application/json; charset=UTF-8\r\n\r\n{{\"name\":\"{name}\",\"mimeType\":\"{Sheet}\",\"parents\":[\"{parent}\"]}}\r\n" +
                                  $"--{b}\r\nContent-Type: text/csv; charset=UTF-8\r\n\r\n{File.ReadAllText(seed)}\r\n--{b}--";
                    await Send("POST", "https://www.googleapis.com/upload/drive/v3/files?uploadType=multipart", token, body, $"multipart/related; boundary={b}");
                    Debug.Log($"[DataGen] Drive 에 {domain}/{name} 생성");
                }

                var output = new Dictionary<string, string>();
                foreach (var parent in domains.Values)
                    foreach (var f in await List($"'{parent}' in parents and mimeType='{Sheet}'", token))
                    {
                        if (f.name.StartsWith("_")) continue;
                        output.Add(f.name, ToJson(await Send("GET", $"{Api}/{f.id}/export?mimeType=text%2Fcsv", token, null, null)));
                    }
                Write(output);
                Debug.Log($"[DataGen] Drive 에서 {output.Count}개 표를 받았다");
            }
            catch (Exception e) { Debug.LogError($"[DataGen] 실패: {e.Message}"); }
        }

        [MenuItem("Tools/GameData/Generate From Seed (오프라인)")]
        public static void FromSeed()
        {
            var output = new Dictionary<string, string>();
            foreach (string seed in Seeds())
                output[Path.GetFileNameWithoutExtension(seed)] = ToJson(File.ReadAllText(seed));
            Write(output);
        }

        private static string[] Seeds() => Directory.GetFiles(SeedDir, "*.csv", SearchOption.AllDirectories);

        private static void Write(Dictionary<string, string> tables)
        {
            Directory.CreateDirectory(JsonDir);
            foreach (var t in tables) File.WriteAllText(Path.Combine(JsonDir, t.Key + ".json"), t.Value);
            AssetDatabase.Refresh();
        }

        public static string ToJson(string csv)
        {
            var rows = Parse(csv.TrimStart('\uFEFF'));
            var json = new StringBuilder("{\"rows\":[");
            var keys = new HashSet<string>();
            for (int r = 2; r < rows.Count; r++)
            {
                if (rows[r][0].Trim().Length == 0) continue;
                if (!keys.Add(rows[r][0].Trim())) throw new Exception($"키가 겹친다: {rows[0][0]} {rows[r][0]}");
                var cells = new List<string>();
                for (int c = 0; c < rows[0].Count; c++)
                {
                    string key = rows[0][c].Trim(), type = rows[1][c].Trim(), v = c < rows[r].Count ? rows[r][c].Trim() : "";
                    if (key.Length == 0 || key.StartsWith("_")) continue;
                    if (v.Length == 0)
                    {
                        if (type.EndsWith("!")) throw new Exception($"{r + 1}행 {key} 가 비었다");
                        continue;
                    }
                    type = type.TrimEnd('!');
                    if (type == "int" || type == "float")
                    {
                        if (!double.TryParse(v, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double n) || type == "int" && n != Math.Floor(n))
                            throw new Exception($"{r + 1}행 {key}: {type} 가 아니다 ({v})");
                        cells.Add($"\"{Esc(key)}\":{n.ToString("R", CultureInfo.InvariantCulture)}");
                    }
                    else cells.Add($"\"{Esc(key)}\":\"{Esc(v)}\"");
                }
                json.Append(keys.Count == 1 ? "\n" : ",\n").Append('{').Append(string.Join(",", cells)).Append('}');
            }
            return json.Append("\n]}\n").ToString();
        }

        private static string Esc(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n");

        private static List<List<string>> Parse(string csv)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < csv.Length; i++)
            {
                char ch = csv[i];
                if (quoted)
                {
                    if (ch != '"') cell.Append(ch);
                    else if (i + 1 < csv.Length && csv[i + 1] == '"') { cell.Append('"'); i++; }
                    else quoted = false;
                }
                else if (ch == '"') quoted = true;
                else if (ch == ',') { row.Add(cell.ToString()); cell.Clear(); }
                else if (ch == '\n') { row.Add(cell.ToString()); cell.Clear(); rows.Add(row); row = new List<string>(); }
                else if (ch != '\r') cell.Append(ch);
            }
            if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
            return rows;
        }

        private static async Task<DriveFile[]> List(string q, string token)
        {
            string json = await Send("GET", $"{Api}?q={UnityWebRequest.EscapeURL(q + " and trashed=false")}&fields=files(id,name)&pageSize=1000", token, null, null);
            return JsonUtility.FromJson<DriveList>(json).files ?? new DriveFile[0];
        }

        private static async Task<string> Send(string method, string url, string token, string body, string type)
        {
            using (var req = new UnityWebRequest(url, method))
            {
                if (body != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                    req.SetRequestHeader("Content-Type", type);
                }
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Authorization", $"Bearer {token}");
                req.timeout = 120;
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result != UnityWebRequest.Result.Success)
                    throw new Exception($"Drive 요청 실패 ({req.responseCode}): {req.downloadHandler.text}");
                return req.downloadHandler.text;
            }
        }

        [Serializable] private class DriveFile { public string id; public string name; }
        [Serializable] private class DriveList { public DriveFile[] files; }
    }
}
