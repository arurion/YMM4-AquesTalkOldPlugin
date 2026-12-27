using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using YukkuriMovieMaker.Controls;
using YukkuriMovieMaker.Plugin.Voice;

namespace AquesTalkOldPlugin
{
    /// <summary>
    /// 旧ライセンス版AquesTalk（2011年1月以前公開のDLL）を
    /// YMM4 Liteで使えるようにする音声合成プラグイン。
    /// DLLは32bit版のみのため、32bitの別プロセス（AqOldHost.exe）経由で合成する。
    /// </summary>
    public class AquesTalkOldVoicePlugin : IVoicePlugin
    {
        public string Name => "AquesTalk旧版プラグイン";

        public IEnumerable<IVoiceSpeaker> Voices =>
            AquesTalkOldSpeaker.VoiceTypes.Select(x => new AquesTalkOldSpeaker(x.id, x.name));

        public bool CanUpdateVoices => false;
        public bool IsVoicesCached => true;
        public Task UpdateVoicesAsync() => Task.CompletedTask;
    }

    public class AquesTalkOldParameter : VoiceParameterBase
    {
        double speed = 100;

        [Display(Name = "話速", Description = "読み上げ速度（%）")]
        [TextBoxSlider("F0", "%", 50, 300, Delay = -1)]
        [Range(50, 300)]
        [DefaultValue(100)]
        public double Speed { get => speed; set => Set(ref speed, value); }
    }

    public class AquesTalkOldSpeaker : IVoiceSpeaker
    {
        // 旧パッケージ（aqtk_mv_20090609）の声種一覧
        public static readonly (string id, string name)[] VoiceTypes =
        [
            ("f1", "女性1"),
            ("f2", "女性2"),
            ("m1", "男性1"),
            ("m2", "男性2"),
            ("r1", "ロボット1"),
            ("imd1", "中性的な声1"),
            ("dvd", "機械的な声（低め）"),
            ("jgr", "機械的な声（高め）"),
        ];

        static readonly SemaphoreSlim semaphore = new(1);

        public string EngineName => "AquesTalk（旧版）";
        public string SpeakerName { get; }
        public string API => "AquesTalkOld";
        public string ID { get; }
        public bool IsVoiceDataCachingRequired => false;
        public SupportedTextFormat Format => SupportedTextFormat.Yukkuri;
        public IVoiceLicense? License => null;
        public IVoiceResource? Resource => null;

        public AquesTalkOldSpeaker(string id, string name)
        {
            ID = id;
            SpeakerName = name;
        }

        public bool IsMatch(string api, string id) => api == API && id == ID;

        public IVoiceParameter CreateVoiceParameter() => new AquesTalkOldParameter();

        public IVoiceParameter MigrateParameter(IVoiceParameter currentParameter)
        {
            if (currentParameter is not AquesTalkOldParameter)
                return CreateVoiceParameter();
            return currentParameter;
        }

        public Task<string> ConvertKanjiToYomiAsync(string text, IVoiceParameter voiceParameter)
        {
            throw new NotImplementedException();
        }

        static string PluginDir =>
            Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";

        public async Task<IVoicePronounce?> CreateVoiceAsync(
            string text, IVoicePronounce? pronounce, IVoiceParameter? parameter, string filePath)
        {
            var param = parameter as AquesTalkOldParameter ?? new AquesTalkOldParameter();
            int speed = (int)Math.Clamp(param.Speed, 50, 300);

            string hostExe = Path.Combine(PluginDir, "AqOldHost.exe");
            string dllPath = Path.Combine(PluginDir, "bin", ID, "AquesTalk.dll");
            if (!File.Exists(hostExe))
                throw new FileNotFoundException("AqOldHost.exe が見つかりません", hostExe);
            if (!File.Exists(dllPath))
                throw new FileNotFoundException("AquesTalk.dll が見つかりません", dllPath);

            Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");

            await semaphore.WaitAsync();
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = hostExe,
                    Arguments = $"\"{dllPath}\" {speed} \"{filePath}\"",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };
                using var process = Process.Start(psi)
                    ?? throw new InvalidOperationException("AqOldHost.exe を起動できませんでした");

                // 旧DLLはShift_JISの音声記号列を受け取る
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                byte[] sjis = Encoding.GetEncoding(932).GetBytes(text);
                await process.StandardInput.BaseStream.WriteAsync(sjis);
                process.StandardInput.Close();

                string stderr = await process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                if (process.ExitCode != 0)
                    throw new InvalidOperationException(
                        $"音声合成に失敗しました (exit={process.ExitCode}) {stderr.Trim()}");
            }
            finally
            {
                semaphore.Release();
            }
            return null;
        }
    }
}
