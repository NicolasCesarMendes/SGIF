using System.ComponentModel.DataAnnotations;

namespace SGIF.Models
{
    // Lista da tela Usuários (somente Administrador)
    public class UsuariosViewModel
    {
        public List<Usuario> Itens { get; set; } = new();
        public int IdLogado { get; set; }   // o administrador não altera a própria conta aqui
    }

    // Formulário de criação/edição de usuário (somente Administrador)
    public class UsuarioFormViewModel
    {
        public int IdUsuario { get; set; }   // 0 = novo

        [Required(ErrorMessage = "O nome é obrigatório")]
        [StringLength(200, ErrorMessage = "Máximo de 200 caracteres")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O e-mail é obrigatório")]
        [EmailAddress(ErrorMessage = "Digite um e-mail válido")]
        [RegularExpression(@"^\S+$", ErrorMessage = "O e-mail não pode conter espaços")]
        [StringLength(150, ErrorMessage = "Máximo de 150 caracteres")]
        public string Email { get; set; } = string.Empty;

        public int NivelAcesso { get; set; } = Usuario.Funcionario;

        // Situação da conta (ativar/desativar fica no modal de edição). Usuário novo nasce ativo.
        public bool Ativo { get; set; } = true;

        // Obrigatória ao criar (conferido no controller). Ao editar, vazio = mantém a senha atual.
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter de 8 a 100 caracteres")]
        [RegularExpression(@"^\S+$", ErrorMessage = "A senha não pode conter espaços")]
        public string? Senha { get; set; }
    }

    // Página "Minha conta": dois formulários independentes (dados e senha)
    public class ContaViewModel
    {
        public PerfilViewModel Perfil { get; set; } = new();
        public SenhaViewModel Senha { get; set; } = new();
        public string NomePerfil { get; set; } = string.Empty;   // só para exibir
        public bool Protegida { get; set; }                       // usuários de teste padrão (ids 1 a 3): dados e senha não mudam
    }

    // Formulário "Meus dados"
    public class PerfilViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [StringLength(200, ErrorMessage = "Máximo de 200 caracteres")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O e-mail é obrigatório")]
        [EmailAddress(ErrorMessage = "Digite um e-mail válido")]
        [RegularExpression(@"^\S+$", ErrorMessage = "O e-mail não pode conter espaços")]
        [StringLength(150, ErrorMessage = "Máximo de 150 caracteres")]
        public string Email { get; set; } = string.Empty;
    }

    // Formulário "Alterar senha"
    public class SenhaViewModel
    {
        [Required(ErrorMessage = "Informe a senha atual")]
        public string SenhaAtual { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a nova senha")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter de 8 a 100 caracteres")]
        [RegularExpression(@"^\S+$", ErrorMessage = "A senha não pode conter espaços")]
        public string NovaSenha { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirme a nova senha")]
        [Compare(nameof(NovaSenha), ErrorMessage = "As senhas não conferem")]
        public string ConfirmarNovaSenha { get; set; } = string.Empty;
    }
}
