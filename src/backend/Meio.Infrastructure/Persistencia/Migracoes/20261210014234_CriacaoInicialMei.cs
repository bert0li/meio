using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Meio.Infrastructure.Persistencia.Migracoes
{
    /// <inheritdoc />
    public partial class CriacaoInicialMei : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "empresas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    RegimeFiscal = table.Column<int>(type: "int", nullable: false),
                    Cnpj = table.Column<string>(type: "varchar(14)", maxLength: 14, nullable: false),
                    RazaoSocial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    NomeFantasia = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    DataAbertura = table.Column<DateTime>(type: "date", nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_empresas", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    Email = table.Column<string>(type: "varchar(254)", maxLength: 254, nullable: false),
                    CriadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    DesativadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    VersaoTermos = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    TermosAceitosEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    EmailConfirmadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    SenhaProtegida = table.Column<string>(type: "varchar(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "assinaturas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReferenciaProvedor = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    CriadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    AtivadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    CanceladaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assinaturas", x => x.Id);
                    table.UniqueConstraint("AK_assinaturas_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_assinaturas_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "autorizacoes_fiscais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Finalidade = table.Column<int>(type: "int", nullable: false),
                    ReferenciaOficial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ConfirmadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ValidaAte = table.Column<DateTime>(type: "date", nullable: true),
                    RevogadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_autorizacoes_fiscais", x => x.Id);
                    table.UniqueConstraint("AK_autorizacoes_fiscais_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_autorizacoes_fiscais_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "avisos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Codigo = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    Mensagem = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    GeradoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    LidoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ResolvidoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_avisos", x => x.Id);
                    table.UniqueConstraint("AK_avisos_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_avisos_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "competencias_das",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    MesReferencia = table.Column<DateTime>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_competencias_das", x => x.Id);
                    table.UniqueConstraint("AK_competencias_das_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_competencias_das_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "documentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    NomeArquivo = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    TipoConteudo = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ChaveArmazenamento = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    GuardadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_documentos", x => x.Id);
                    table.UniqueConstraint("AK_documentos_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_documentos_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "servicos_prestados",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Nome = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    CodigoTributacaoNacional = table.Column<string>(type: "varchar(6)", maxLength: 6, nullable: false),
                    CodigoMunicipio = table.Column<string>(type: "varchar(7)", maxLength: 7, nullable: false),
                    ValorPadrao = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: true),
                    ArquivadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_servicos_prestados", x => x.Id);
                    table.UniqueConstraint("AK_servicos_prestados_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_servicos_prestados_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "tomadores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Cnpj = table.Column<string>(type: "varchar(14)", maxLength: 14, nullable: false),
                    Nome = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    CodigoMunicipio = table.Column<string>(type: "varchar(7)", maxLength: 7, nullable: true),
                    ArquivadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tomadores", x => x.Id);
                    table.UniqueConstraint("AK_tomadores_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_tomadores_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "convites",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmitidoPorUsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmitidoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    AceitoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    ExpiraEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    RevogadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_convites", x => x.Id);
                    table.UniqueConstraint("AK_convites_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_convites_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_convites_usuarios_EmitidoPorUsuarioId",
                        column: x => x.EmitidoPorUsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "registros_auditoria",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Acao = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    TipoRegistro = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    RegistroId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Resultado = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    Motivo = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    OcorridoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Correlacao = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_registros_auditoria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_registros_auditoria_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_registros_auditoria_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "triagens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: true),
                    RevisaoRegras = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    DadosAvaliados = table.Column<string>(type: "json", nullable: false),
                    Pendencias = table.Column<string>(type: "json", nullable: false),
                    AvaliadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_triagens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_triagens_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_triagens_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "vinculos_empresa",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    VinculadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    RevogadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vinculos_empresa", x => x.Id);
                    table.UniqueConstraint("AK_vinculos_empresa_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_vinculos_empresa_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_vinculos_empresa_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cobrancas_assinatura",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AssinaturaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ReferenciaProvedor = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    Vencimento = table.Column<DateTime>(type: "date", nullable: false),
                    SituacaoPagamento = table.Column<int>(type: "int", nullable: false),
                    PagamentoConfirmadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cobrancas_assinatura", x => x.Id);
                    table.UniqueConstraint("AK_cobrancas_assinatura_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_cobrancas_assinatura_assinaturas_EmpresaId_AssinaturaId",
                        columns: x => new { x.EmpresaId, x.AssinaturaId },
                        principalTable: "assinaturas",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cobrancas_assinatura_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "declaracoes_anuais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AnoReferencia = table.Column<int>(type: "int", nullable: false),
                    FaturamentoDeclarado = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    TeveEmpregado = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    ConfirmadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    TransmitidaEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    DocumentoReciboId = table.Column<Guid>(type: "char(36)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_declaracoes_anuais", x => x.Id);
                    table.UniqueConstraint("AK_declaracoes_anuais_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_declaracoes_anuais_documentos_EmpresaId_DocumentoReciboId",
                        columns: x => new { x.EmpresaId, x.DocumentoReciboId },
                        principalTable: "documentos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_declaracoes_anuais_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "guias_das",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CompetenciaDasId = table.Column<Guid>(type: "char(36)", nullable: false),
                    DocumentoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    IdentificadorOficial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    Vencimento = table.Column<DateTime>(type: "date", nullable: false),
                    LinhaDigitavel = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    ObtidaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_guias_das", x => x.Id);
                    table.UniqueConstraint("AK_guias_das_EmpresaId_CompetenciaDasId_Id", x => new { x.EmpresaId, x.CompetenciaDasId, x.Id });
                    table.UniqueConstraint("AK_guias_das_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_guias_das_competencias_das_EmpresaId_CompetenciaDasId",
                        columns: x => new { x.EmpresaId, x.CompetenciaDasId },
                        principalTable: "competencias_das",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_guias_das_documentos_EmpresaId_DocumentoId",
                        columns: x => new { x.EmpresaId, x.DocumentoId },
                        principalTable: "documentos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_guias_das_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "agendamentos_nota_fiscal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TomadorId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ServicoPrestadoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AutorizadoPorUsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AutorizadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    DiaDoMes = table.Column<int>(type: "int", nullable: true),
                    PausadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agendamentos_nota_fiscal", x => x.Id);
                    table.UniqueConstraint("AK_agendamentos_nota_fiscal_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_agendamentos_nota_fiscal_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_agendamentos_nota_fiscal_servicos_prestados_EmpresaId_Servic~",
                        columns: x => new { x.EmpresaId, x.ServicoPrestadoId },
                        principalTable: "servicos_prestados",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_agendamentos_nota_fiscal_tomadores_EmpresaId_TomadorId",
                        columns: x => new { x.EmpresaId, x.TomadorId },
                        principalTable: "tomadores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_agendamentos_nota_fiscal_usuarios_AutorizadoPorUsuarioId",
                        column: x => x.AutorizadoPorUsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "encaminhamentos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: true),
                    TriagemId = table.Column<Guid>(type: "char(36)", nullable: true),
                    UsuarioId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Motivo = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    RegistradoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    AutorizadoPeloClienteEm = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_encaminhamentos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_encaminhamentos_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_encaminhamentos_triagens_TriagemId",
                        column: x => x.TriagemId,
                        principalTable: "triagens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_encaminhamentos_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "pagamentos_das",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    CompetenciaDasId = table.Column<Guid>(type: "char(36)", nullable: false),
                    GuiaDasId = table.Column<Guid>(type: "char(36)", nullable: true),
                    IdentificadorOficial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ValorPago = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    DataPagamento = table.Column<DateTime>(type: "date", nullable: false),
                    ConfirmadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamentos_das", x => x.Id);
                    table.UniqueConstraint("AK_pagamentos_das_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_pagamentos_das_competencias_das_EmpresaId_CompetenciaDasId",
                        columns: x => new { x.EmpresaId, x.CompetenciaDasId },
                        principalTable: "competencias_das",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagamentos_das_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pagamentos_das_guias_das_EmpresaId_CompetenciaDasId_GuiaDasId",
                        columns: x => new { x.EmpresaId, x.CompetenciaDasId, x.GuiaDasId },
                        principalTable: "guias_das",
                        principalColumns: new[] { "EmpresaId", "CompetenciaDasId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "pedidos_nota_fiscal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    TomadorId = table.Column<Guid>(type: "char(36)", nullable: false),
                    ServicoPrestadoId = table.Column<Guid>(type: "char(36)", nullable: false),
                    AgendamentoNotaFiscalId = table.Column<Guid>(type: "char(36)", nullable: true),
                    CompetenciaAgendamento = table.Column<DateTime>(type: "date", nullable: true),
                    ChaveIdempotencia = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_bin"),
                    DocumentoTomadorNaEmissao = table.Column<string>(type: "varchar(14)", maxLength: 14, nullable: false),
                    NomeTomadorNaEmissao = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    DescricaoServicoNaEmissao = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    CodigoTributacaoNacional = table.Column<string>(type: "varchar(6)", maxLength: 6, nullable: false),
                    CodigoMunicipio = table.Column<string>(type: "varchar(7)", maxLength: 7, nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    DataPrestacao = table.Column<DateTime>(type: "date", nullable: false),
                    Situacao = table.Column<int>(type: "int", nullable: false),
                    SolicitadoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    IdentificadorDps = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pedidos_nota_fiscal", x => x.Id);
                    table.UniqueConstraint("AK_pedidos_nota_fiscal_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_pedidos_nota_fiscal_agendamentos_nota_fiscal_EmpresaId_Agend~",
                        columns: x => new { x.EmpresaId, x.AgendamentoNotaFiscalId },
                        principalTable: "agendamentos_nota_fiscal",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_nota_fiscal_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_nota_fiscal_servicos_prestados_EmpresaId_ServicoPres~",
                        columns: x => new { x.EmpresaId, x.ServicoPrestadoId },
                        principalTable: "servicos_prestados",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pedidos_nota_fiscal_tomadores_EmpresaId_TomadorId",
                        columns: x => new { x.EmpresaId, x.TomadorId },
                        principalTable: "tomadores",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notas_fiscais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    PedidoNotaFiscalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Numero = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    ChaveAcesso = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false),
                    AutorizadaEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    DocumentoXmlId = table.Column<Guid>(type: "char(36)", nullable: true),
                    DocumentoPdfId = table.Column<Guid>(type: "char(36)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notas_fiscais", x => x.Id);
                    table.UniqueConstraint("AK_notas_fiscais_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_notas_fiscais_documentos_EmpresaId_DocumentoPdfId",
                        columns: x => new { x.EmpresaId, x.DocumentoPdfId },
                        principalTable: "documentos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notas_fiscais_documentos_EmpresaId_DocumentoXmlId",
                        columns: x => new { x.EmpresaId, x.DocumentoXmlId },
                        principalTable: "documentos",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notas_fiscais_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notas_fiscais_pedidos_nota_fiscal_EmpresaId_PedidoNotaFiscal~",
                        columns: x => new { x.EmpresaId, x.PedidoNotaFiscalId },
                        principalTable: "pedidos_nota_fiscal",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "eventos_nota_fiscal",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    NotaFiscalId = table.Column<Guid>(type: "char(36)", nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    RegistradoNoEmissorEm = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    RegistradoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    ProtocoloOficial = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true),
                    Motivo = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_eventos_nota_fiscal", x => x.Id);
                    table.UniqueConstraint("AK_eventos_nota_fiscal_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_eventos_nota_fiscal_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_eventos_nota_fiscal_notas_fiscais_EmpresaId_NotaFiscalId",
                        columns: x => new { x.EmpresaId, x.NotaFiscalId },
                        principalTable: "notas_fiscais",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "lancamentos_receita",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "char(36)", nullable: false),
                    EmpresaId = table.Column<Guid>(type: "char(36)", nullable: false),
                    NotaFiscalId = table.Column<Guid>(type: "char(36)", nullable: true),
                    Origem = table.Column<int>(type: "int", nullable: false),
                    Valor = table.Column<decimal>(type: "decimal(19,2)", precision: 19, scale: 2, nullable: false),
                    InicioPeriodo = table.Column<DateTime>(type: "date", nullable: false),
                    FimPeriodo = table.Column<DateTime>(type: "date", nullable: false),
                    RegistradoEm = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lancamentos_receita", x => x.Id);
                    table.UniqueConstraint("AK_lancamentos_receita_EmpresaId_Id", x => new { x.EmpresaId, x.Id });
                    table.ForeignKey(
                        name: "FK_lancamentos_receita_empresas_EmpresaId",
                        column: x => x.EmpresaId,
                        principalTable: "empresas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_lancamentos_receita_notas_fiscais_EmpresaId_NotaFiscalId",
                        columns: x => new { x.EmpresaId, x.NotaFiscalId },
                        principalTable: "notas_fiscais",
                        principalColumns: new[] { "EmpresaId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_agendamentos_nota_fiscal_AutorizadoPorUsuarioId",
                table: "agendamentos_nota_fiscal",
                column: "AutorizadoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_agendamentos_nota_fiscal_EmpresaId_ServicoPrestadoId",
                table: "agendamentos_nota_fiscal",
                columns: new[] { "EmpresaId", "ServicoPrestadoId" });

            migrationBuilder.CreateIndex(
                name: "IX_agendamentos_nota_fiscal_EmpresaId_TomadorId",
                table: "agendamentos_nota_fiscal",
                columns: new[] { "EmpresaId", "TomadorId" });

            migrationBuilder.CreateIndex(
                name: "IX_assinaturas_ReferenciaProvedor",
                table: "assinaturas",
                column: "ReferenciaProvedor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_autorizacoes_fiscais_EmpresaId_Finalidade_ConfirmadaEm",
                table: "autorizacoes_fiscais",
                columns: new[] { "EmpresaId", "Finalidade", "ConfirmadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_avisos_EmpresaId_GeradoEm",
                table: "avisos",
                columns: new[] { "EmpresaId", "GeradoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_assinatura_EmpresaId_AssinaturaId",
                table: "cobrancas_assinatura",
                columns: new[] { "EmpresaId", "AssinaturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_assinatura_ReferenciaProvedor",
                table: "cobrancas_assinatura",
                column: "ReferenciaProvedor",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_competencias_das_EmpresaId_MesReferencia",
                table: "competencias_das",
                columns: new[] { "EmpresaId", "MesReferencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_convites_EmitidoPorUsuarioId",
                table: "convites",
                column: "EmitidoPorUsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_declaracoes_anuais_EmpresaId_AnoReferencia",
                table: "declaracoes_anuais",
                columns: new[] { "EmpresaId", "AnoReferencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_declaracoes_anuais_EmpresaId_DocumentoReciboId",
                table: "declaracoes_anuais",
                columns: new[] { "EmpresaId", "DocumentoReciboId" });

            migrationBuilder.CreateIndex(
                name: "IX_documentos_EmpresaId_ChaveArmazenamento",
                table: "documentos",
                columns: new[] { "EmpresaId", "ChaveArmazenamento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_empresas_Cnpj",
                table: "empresas",
                column: "Cnpj",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_encaminhamentos_EmpresaId",
                table: "encaminhamentos",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_encaminhamentos_TriagemId",
                table: "encaminhamentos",
                column: "TriagemId");

            migrationBuilder.CreateIndex(
                name: "IX_encaminhamentos_UsuarioId",
                table: "encaminhamentos",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_eventos_nota_fiscal_EmpresaId_NotaFiscalId_RegistradoEm",
                table: "eventos_nota_fiscal",
                columns: new[] { "EmpresaId", "NotaFiscalId", "RegistradoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_guias_das_EmpresaId_DocumentoId",
                table: "guias_das",
                columns: new[] { "EmpresaId", "DocumentoId" });

            migrationBuilder.CreateIndex(
                name: "IX_guias_das_EmpresaId_IdentificadorOficial",
                table: "guias_das",
                columns: new[] { "EmpresaId", "IdentificadorOficial" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_lancamentos_receita_EmpresaId_InicioPeriodo",
                table: "lancamentos_receita",
                columns: new[] { "EmpresaId", "InicioPeriodo" });

            migrationBuilder.CreateIndex(
                name: "IX_lancamentos_receita_EmpresaId_NotaFiscalId",
                table: "lancamentos_receita",
                columns: new[] { "EmpresaId", "NotaFiscalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notas_fiscais_ChaveAcesso",
                table: "notas_fiscais",
                column: "ChaveAcesso",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notas_fiscais_EmpresaId_DocumentoPdfId",
                table: "notas_fiscais",
                columns: new[] { "EmpresaId", "DocumentoPdfId" });

            migrationBuilder.CreateIndex(
                name: "IX_notas_fiscais_EmpresaId_DocumentoXmlId",
                table: "notas_fiscais",
                columns: new[] { "EmpresaId", "DocumentoXmlId" });

            migrationBuilder.CreateIndex(
                name: "IX_notas_fiscais_EmpresaId_PedidoNotaFiscalId",
                table: "notas_fiscais",
                columns: new[] { "EmpresaId", "PedidoNotaFiscalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_das_EmpresaId_CompetenciaDasId_GuiaDasId",
                table: "pagamentos_das",
                columns: new[] { "EmpresaId", "CompetenciaDasId", "GuiaDasId" });

            migrationBuilder.CreateIndex(
                name: "IX_pagamentos_das_EmpresaId_IdentificadorOficial",
                table: "pagamentos_das",
                columns: new[] { "EmpresaId", "IdentificadorOficial" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_EmpresaId_AgendamentoNotaFiscalId_Compet~",
                table: "pedidos_nota_fiscal",
                columns: new[] { "EmpresaId", "AgendamentoNotaFiscalId", "CompetenciaAgendamento" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_EmpresaId_ChaveIdempotencia",
                table: "pedidos_nota_fiscal",
                columns: new[] { "EmpresaId", "ChaveIdempotencia" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_EmpresaId_ServicoPrestadoId",
                table: "pedidos_nota_fiscal",
                columns: new[] { "EmpresaId", "ServicoPrestadoId" });

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_EmpresaId_SolicitadoEm",
                table: "pedidos_nota_fiscal",
                columns: new[] { "EmpresaId", "SolicitadoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_pedidos_nota_fiscal_EmpresaId_TomadorId",
                table: "pedidos_nota_fiscal",
                columns: new[] { "EmpresaId", "TomadorId" });

            migrationBuilder.CreateIndex(
                name: "IX_registros_auditoria_EmpresaId_OcorridoEm",
                table: "registros_auditoria",
                columns: new[] { "EmpresaId", "OcorridoEm" });

            migrationBuilder.CreateIndex(
                name: "IX_registros_auditoria_UsuarioId",
                table: "registros_auditoria",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_servicos_prestados_EmpresaId_Nome",
                table: "servicos_prestados",
                columns: new[] { "EmpresaId", "Nome" });

            migrationBuilder.CreateIndex(
                name: "IX_tomadores_EmpresaId_Cnpj",
                table: "tomadores",
                columns: new[] { "EmpresaId", "Cnpj" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_triagens_EmpresaId",
                table: "triagens",
                column: "EmpresaId");

            migrationBuilder.CreateIndex(
                name: "IX_triagens_UsuarioId_AvaliadaEm",
                table: "triagens",
                columns: new[] { "UsuarioId", "AvaliadaEm" });

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_Email",
                table: "usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vinculos_empresa_UsuarioId_EmpresaId",
                table: "vinculos_empresa",
                columns: new[] { "UsuarioId", "EmpresaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "autorizacoes_fiscais");

            migrationBuilder.DropTable(
                name: "avisos");

            migrationBuilder.DropTable(
                name: "cobrancas_assinatura");

            migrationBuilder.DropTable(
                name: "convites");

            migrationBuilder.DropTable(
                name: "declaracoes_anuais");

            migrationBuilder.DropTable(
                name: "encaminhamentos");

            migrationBuilder.DropTable(
                name: "eventos_nota_fiscal");

            migrationBuilder.DropTable(
                name: "lancamentos_receita");

            migrationBuilder.DropTable(
                name: "pagamentos_das");

            migrationBuilder.DropTable(
                name: "registros_auditoria");

            migrationBuilder.DropTable(
                name: "vinculos_empresa");

            migrationBuilder.DropTable(
                name: "assinaturas");

            migrationBuilder.DropTable(
                name: "triagens");

            migrationBuilder.DropTable(
                name: "notas_fiscais");

            migrationBuilder.DropTable(
                name: "guias_das");

            migrationBuilder.DropTable(
                name: "pedidos_nota_fiscal");

            migrationBuilder.DropTable(
                name: "competencias_das");

            migrationBuilder.DropTable(
                name: "documentos");

            migrationBuilder.DropTable(
                name: "agendamentos_nota_fiscal");

            migrationBuilder.DropTable(
                name: "servicos_prestados");

            migrationBuilder.DropTable(
                name: "tomadores");

            migrationBuilder.DropTable(
                name: "usuarios");

            migrationBuilder.DropTable(
                name: "empresas");
        }
    }
}
