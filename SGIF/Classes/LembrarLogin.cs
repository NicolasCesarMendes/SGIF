using Microsoft.AspNetCore.DataProtection;
using SGIF.Models;

namespace SGIF.Classes
{
    // "Manter-me conectado": guarda o id do usuário num cookie protegido (criptografado e com validade),
    // para refazer a sessão quando ela expirar ou o navegador for fechado. A senha nunca vai no cookie.
    public class LembrarLogin
    {
        private const string NomeCookie = "sgif-lembrar";
        private const int Dias = 14;
        private readonly ITimeLimitedDataProtector _protetor;

        public LembrarLogin(IDataProtectionProvider provedor)
        {
            _protetor = provedor.CreateProtector("SGIF.LembrarLogin").ToTimeLimitedDataProtector();
        }

        // Chamado no login quando a caixa foi marcada
        public void Lembrar(HttpContext http, int idUsuario)
        {
            string valor = _protetor.Protect(idUsuario.ToString(), TimeSpan.FromDays(Dias));

            http.Response.Cookies.Append(NomeCookie, valor, new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = http.Request.IsHttps,
                IsEssential = true,
                Expires = DateTimeOffset.UtcNow.AddDays(Dias)
            });
        }

        // Chamado no logout (e quando a conta é desativada)
        public void Esquecer(HttpContext http)
        {
            http.Response.Cookies.Delete(NomeCookie);
        }

        // Sem sessão: tenta refazê-la pelo cookie. Devolve false se não houver cookie válido ou se a conta estiver desativada.
        public bool Restaurar(HttpContext http)
        {
            if (!http.Request.Cookies.TryGetValue(NomeCookie, out string? valor) || string.IsNullOrEmpty(valor))
            {
                return false;
            }

            try
            {
                if (!int.TryParse(_protetor.Unprotect(valor), out int idUsuario))
                {
                    return false;
                }

                Usuario? usuario = http.RequestServices.GetRequiredService<Usuarios>().BuscarPorId(idUsuario);

                if (usuario == null || !usuario.Ativo)
                {
                    Esquecer(http);
                    return false;
                }

                http.Session.SetString("idUsuario", usuario.IdUsuario.ToString());
                http.Session.SetString("nome", usuario.Nome);
                http.Session.SetString("email", usuario.Email);
                http.Session.SetString("nivelAcesso", usuario.NivelAcesso.ToString());
                return true;
            }
            catch (Exception)
            {
                // Cookie vencido, adulterado ou de outra chave: ignora e pede login normal
                Esquecer(http);
                return false;
            }
        }
    }
}
