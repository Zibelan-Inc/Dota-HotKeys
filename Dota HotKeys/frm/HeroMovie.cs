using System;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using Dota_HotKeys.Class;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Dota_HotKeys.frm
{
    /// <summary>
    /// Reproduce el video de un heroe encima de su foto. Los videos son los del propio
    /// juego (WebM), y Windows los sabe leer con WebView2, que viene con Windows 11 y
    /// casi siempre con Windows 10. Si no esta, se queda la foto fija.
    /// </summary>
    internal sealed class HeroMovie : IDisposable
    {
        private const string Host = "https://heroes.example/";
        private const string Page =
            "<!DOCTYPE html><html><body style='margin:0;overflow:hidden;background:#1f2023'>" +
            "<video id='v' muted loop playsinline style='display:block;width:100vw;height:100vh;object-fit:cover'></video><script>" +
            "const v=document.getElementById('v');let now='';" +
            "v.addEventListener('playing',()=>v.requestVideoFrameCallback(()=>chrome.webview.postMessage(now)));" +
            "chrome.webview.addEventListener('message',e=>{now=e.data;" +
            "if(now){v.src='" + Host + "'+now;v.play().catch(()=>{});}else{v.pause();v.removeAttribute('src');v.load();}});" +
            "</script></body></html>";

        // Falta WebView2 o no arranca: no se vuelve a intentar en cada foto.
        private static bool _broken;
        private static Task<CoreWebView2Environment> _environment;

        private readonly Control _parent;
        private readonly HeroPictures _pictures;
        private readonly AppCore _core = AppCore.Current;
        private WebView2 _view;
        private bool _ready;
        private bool _allowed;
        private string _wanted = "";
        private Rectangle _bounds;

        public HeroMovie(Control parent, HeroPictures pictures)
        {
            _parent = parent;
            _pictures = pictures;
            _core.Ticked += Follow;
        }

        /// <summary>Con la ventana a la vista y sin partida en marcha: jugando no gasta nada.</summary>
        private bool Allowed
        {
            get { return _parent.Visible && !_core.Session.Live; }
        }

        /// <summary>Empieza el video en ese hueco. La foto se ve hasta que hay imagen.</summary>
        public void Play(HeroInfo hero, Rectangle bounds)
        {
            _bounds = bounds;
            _wanted = _pictures.HasMovie(hero) ? HeroPictures.MovieName(hero) : "";
            Refresh();
        }

        public void Stop()
        {
            _wanted = "";
            Refresh();
        }

        private void Refresh()
        {
            if (_view != null)
                PutAside();
            _allowed = Allowed;
            if (_broken || (_view == null && _wanted.Length == 0) || !_allowed)
                return;
            if (_view == null)
                Start();
            else if (_ready)
                Send();
        }

        /// <summary>Fuera de la vista, pero sin ocultarla: un video oculto no avanza.</summary>
        private void PutAside()
        {
            _view.SetBounds(-_bounds.Width - 50, 0, _bounds.Width, _bounds.Height);
        }

        private void Start()
        {
            try
            {
                Create();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        // Aparte: si falta la DLL de WebView2, el fallo salta al entrar aqui y se puede recoger.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Create()
        {
            if (_environment == null)
            {
                CoreWebView2Environment.SetLoaderDllFolderPath(Path.Combine(AppCore.AppFolder, Environment.Is64BitProcess ? "x64" : "x86"));
                // Sin esto, Edge puede dar por tapada la zona de fuera y parar el video.
                CoreWebView2EnvironmentOptions options = new CoreWebView2EnvironmentOptions("--disable-features=CalculateNativeWinOcclusion");
                _environment = CoreWebView2Environment.CreateAsync(null, Path.Combine(AppCore.LocalFolder, "WebView2"), options);
            }
            // Desactivada: los clics y el raton siguen llegando a la pagina que hay debajo.
            _view = new WebView2 { Enabled = false, TabStop = false, DefaultBackgroundColor = Ui.Back };
            _ready = false;
            PutAside();
            _parent.Controls.Add(_view);
            Prepare(_view);
        }

        private async void Prepare(WebView2 view)
        {
            try
            {
                await view.EnsureCoreWebView2Async(await _environment);
                if (view != _view)
                    return;
                CoreWebView2 core = view.CoreWebView2;
                core.Settings.AreDefaultContextMenusEnabled = false;
                core.Settings.AreDevToolsEnabled = false;
                core.Settings.IsStatusBarEnabled = false;
                core.SetVirtualHostNameToFolderMapping(new Uri(Host).Host, _pictures.MovieFolder, CoreWebView2HostResourceAccessKind.Allow);
                core.ProcessFailed += (s, e) =>
                {
                    bool browser = e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited;
                    if (view != _view || (!browser && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited))
                        return;
                    // Se cerro Edge por su cuenta: queda la foto, y el proximo video abre otro.
                    if (browser)
                        _environment = null;
                    _ready = false;
                    _parent.BeginInvoke((Action)(() =>
                    {
                        if (view == _view)
                            Close();
                    }));
                };
                core.NavigationCompleted += (s, e) =>
                {
                    if (view != _view)
                        return;
                    _ready = true;
                    Send();
                };
                core.WebMessageReceived += (s, e) =>
                {
                    // Puede llegar tarde, cuando el raton ya esta en otro heroe.
                    if (view == _view && _wanted.Length > 0 && e.TryGetWebMessageAsString() == _wanted)
                        view.Bounds = _bounds;
                };
                core.NavigateToString(Page);
            }
            catch (Exception ex)
            {
                if (view == _view)
                    Fail(ex);
            }
        }

        private void Send()
        {
            _view.CoreWebView2.PostWebMessageAsString(_wanted);
        }

        private void Fail(Exception ex)
        {
            _broken = true;
            Close();
            if (ex is WebView2RuntimeNotFoundException)
                AppLog.Add(Txt.Get("Las fotos no se mueven porque falta WebView2 de Microsoft: https://go.microsoft.com/fwlink/p/?LinkId=2124703",
                                   "Pictures do not move because Microsoft WebView2 is missing: https://go.microsoft.com/fwlink/p/?LinkId=2124703"));
            else
                AppLog.Error(Txt.Get("fotos animadas", "animated pictures"), ex);
        }

        /// <summary>
        /// Al esconder la ventana o empezar la partida se cierra: son procesos de Edge
        /// ocupando memoria. Se mira cada poco porque, al esconder la ventana, los
        /// controles de dentro no reciben VisibleChanged.
        /// </summary>
        private void Follow()
        {
            if (Allowed == _allowed)
                return;
            _allowed = !_allowed;
            if (_allowed)
                Refresh();
            else
                Close();
        }

        private void Close()
        {
            WebView2 view = _view;
            _view = null;
            _ready = false;
            if (view != null)
                view.Dispose();
        }

        public void Dispose()
        {
            _core.Ticked -= Follow;
            _wanted = "";
            Close();
        }
    }
}
