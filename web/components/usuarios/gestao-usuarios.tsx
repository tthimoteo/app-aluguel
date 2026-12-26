"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, useTransition, useEffect, type ReactNode } from "react";
import { toast } from "sonner";
import { CardField, DataList, DesktopTable, MobileCard } from "@/components/data/data-list";
import { EmptyState } from "@/components/data/empty-state";
import { FiltroStatus } from "@/components/data/filtro-status";
import { PageHeader } from "@/components/data/page-header";
import { SearchForm } from "@/components/data/search-form";
import { StatusBadge } from "@/components/data/status-badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { OPCOES_STATUS_USUARIO, rotuloStatus, statusParaApi } from "@/lib/filtro-status";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { bff, type AtualizacaoUsuarioInput, type NovoUsuarioInput } from "@/lib/api/browser";
import type { Usuario } from "@/lib/api/types";
import { formatarCpfCnpj, formatarData, formatarDataHora, mascaraCpfCnpj, mascaraTelefone } from "@/lib/format";
import { cn } from "@/lib/utils";

type Painel =
  | { tipo: "criar" }
  | { tipo: "detalhe"; usuario: Usuario }
  | { tipo: "editar"; usuario: Usuario }
  | { tipo: "senha"; usuario: Usuario }
  | { tipo: "excluir"; usuario: Usuario };

const PERFIS = ["Gestor", "Analista"] as const;
const STATUS = ["Ativo", "Inativo", "Bloqueado"] as const;

const selectClass =
  "h-10 w-full rounded-[4px] border border-input bg-transparent px-3 text-sm text-foreground outline-none focus-visible:border-primary focus-visible:ring-[3px] focus-visible:ring-primary/20 dark:bg-input/30 dark:scheme-dark";

export function GestaoUsuarios({
  usuarios,
  total,
  clienteId,
  clienteNome,
  termo,
  status,
  podeAlterarSenha = false,
}: {
  usuarios: Usuario[];
  total: number;
  clienteId: string;
  clienteNome?: string;
  termo?: string;
  status?: string;
  /** Somente Administrador pode redefinir senha de outro usuário. */
  podeAlterarSenha?: boolean;
}) {
  const router = useRouter();
  const [painel, setPainel] = useState<Painel | null>(null);
  const [pending, startTransition] = useTransition();
  const [erro, setErro] = useState<string | null>(null);

  function fechar() {
    setPainel(null);
    setErro(null);
  }

  function abrirDetalhe(usuario: Usuario) {
    setErro(null);
    setPainel({ tipo: "detalhe", usuario });
    void bff
      .usuario(usuario.id, clienteId)
      .then((atual) => setPainel((atualPainel) => (atualPainel?.tipo === "detalhe" ? { tipo: "detalhe", usuario: atual } : atualPainel)))
      .catch(() => undefined);
  }

  function recarregar() {
    startTransition(() => {
      router.refresh();
    });
  }

  async function onCriar(
    form: FormData,
    vinculandoExistente: boolean,
    identidade?: { nome: string; email: string; telefone: string | null } | null,
  ) {
    setErro(null);
    const dados: NovoUsuarioInput = {
      clienteId,
      nome: (identidade?.nome ?? String(form.get("nome") ?? "")).trim(),
      email: (identidade?.email ?? String(form.get("email") ?? "")).trim(),
      cpf: String(form.get("cpf") ?? "").trim() || null,
      telefone: (identidade?.telefone ?? String(form.get("telefone") ?? "").trim()) || null,
      perfil: form.get("perfil") === "Gestor" ? "Gestor" : "Analista",
      senha: vinculandoExistente ? null : String(form.get("senha") ?? "") || null,
    };
    try {
      await bff.criarUsuario(dados);
      toast.success(vinculandoExistente ? "Usuário vinculado a este locador." : "Usuário incluído.");
      fechar();
      recarregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível incluir o usuário.");
    }
  }

  async function onEditar(usuario: Usuario, form: FormData) {
    setErro(null);
    const dados: AtualizacaoUsuarioInput = {
      nome: String(form.get("nome") ?? "").trim(),
      email: String(form.get("email") ?? "").trim(),
      telefone: String(form.get("telefone") ?? "").trim() || null,
      perfil: form.get("perfil") === "Gestor" ? "Gestor" : "Analista",
      status: statusDoForm(form.get("status")),
    };
    try {
      const atualizado = await bff.atualizarUsuario(usuario.id, dados, clienteId);
      toast.success("Usuário atualizado.");
      setPainel({ tipo: "detalhe", usuario: atualizado });
      recarregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível atualizar o usuário.");
    }
  }

  async function onRemover(usuario: Usuario) {
    setErro(null);
    try {
      await bff.removerUsuario(usuario.id, clienteId);
      toast.success("Usuário removido.");
      fechar();
      recarregar();
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível remover o usuário.");
    }
  }

  async function onAlterarSenha(usuario: Usuario, form: FormData) {
    setErro(null);
    const novaSenha = String(form.get("novaSenha") ?? "");
    const confirmacao = String(form.get("confirmacao") ?? "");
    if (novaSenha.length < 10) {
      setErro("A senha deve ter ao menos 10 caracteres.");
      return;
    }
    if (novaSenha !== confirmacao) {
      setErro("A confirmação não confere com a nova senha.");
      return;
    }
    try {
      await bff.alterarSenhaUsuario(usuario.id, novaSenha, clienteId);
      toast.success("Senha alterada.");
      setPainel({ tipo: "detalhe", usuario });
    } catch (e) {
      setErro(e instanceof Error ? e.message : "Não foi possível alterar a senha.");
    }
  }

  return (
    <div>
      <p className="mb-3">
        <Link href="/usuarios" className="text-sm font-medium text-primary hover:text-primary/80">
          ← Locadores
        </Link>
      </p>
      <PageHeader
        titulo="Usuários"
        descricao={
          clienteNome
            ? `Usuários de ${clienteNome} (Gestor e Analista). Limite conforme o plano.`
            : "Usuários do locador (Gestor e Analista). Limite conforme o plano."
        }
        acao={
          <Button
            type="button"
            className={cn(buttonVariants(), "h-9 rounded-[4px] px-4")}
            onClick={() => {
              setErro(null);
              setPainel({ tipo: "criar" });
            }}
          >
            Incluir usuário
          </Button>
        }
      />
      <div className="flex flex-wrap items-start gap-4">
        <SearchForm
          placeholder="Nome ou e-mail"
          defaultValue={termo}
          hidden={status ? { clienteId, status } : { clienteId }}
        />
        <FiltroStatus opcoes={OPCOES_STATUS_USUARIO} id="filtro-status-usuarios" className="h-10" />
      </div>

      {usuarios.length === 0 ? (
        <EmptyState
          mensagem={
            statusParaApi(status, OPCOES_STATUS_USUARIO)
              ? `Nenhum usuário no filtro "${rotuloStatus(status, OPCOES_STATUS_USUARIO)}".`
              : "Nenhum usuário cadastrado neste locador."
          }
        />
      ) : (
        <DataList
          desktop={
            <DesktopTable>
              <Table>
                <TableHeader className="bg-[#34495e] [&_th]:text-white">
                  <TableRow className="hover:bg-transparent">
                    <TableHead className="text-white">Nome</TableHead>
                    <TableHead className="text-white">E-mail</TableHead>
                    <TableHead className="text-white">Perfil</TableHead>
                    <TableHead className="text-white">Último login</TableHead>
                    <TableHead className="text-white">Status</TableHead>
                    <TableHead className="text-white">Ações</TableHead>
                  </TableRow>
                </TableHeader>
                <TableBody>
                  {usuarios.map((u) => (
                    <TableRow
                      key={u.id}
                      data-usuario-id={u.id}
                      className="cursor-pointer"
                      onClick={() => abrirDetalhe(u)}
                      onKeyDown={(ev) => {
                        if (ev.key === "Enter" || ev.key === " ") {
                          ev.preventDefault();
                          abrirDetalhe(u);
                        }
                      }}
                      tabIndex={0}
                      aria-label={`Ver detalhes de ${u.nome}`}
                    >
                      <TableCell className="font-medium">{u.nome}</TableCell>
                      <TableCell>{u.email}</TableCell>
                      <TableCell>
                        <StatusBadge status={u.perfil} />
                      </TableCell>
                      <TableCell>{formatarData(u.ultimoLogin)}</TableCell>
                      <TableCell>
                        <StatusBadge status={u.status} />
                      </TableCell>
                      <TableCell>
                        <div className="flex flex-wrap gap-2" onClick={(ev) => ev.stopPropagation()}>
                          <Button
                            type="button"
                            className="h-8 rounded-[4px] bg-primary px-3 text-xs text-primary-foreground hover:bg-[#C55A32]"
                            onClick={() => {
                              setErro(null);
                              setPainel({ tipo: "editar", usuario: u });
                            }}
                          >
                            Editar
                          </Button>
                          {podeAlterarSenha ? (
                            <Button
                              type="button"
                              variant="outline"
                              className="h-8 rounded-[4px] px-3 text-xs"
                              onClick={() => {
                                setErro(null);
                                setPainel({ tipo: "senha", usuario: u });
                              }}
                            >
                              Senha
                            </Button>
                          ) : null}
                          <Button
                            type="button"
                            className="h-8 rounded-[4px] bg-[#E74C3C] px-3 text-xs text-white hover:bg-[#C0392B]"
                            onClick={() => {
                              setErro(null);
                              setPainel({ tipo: "excluir", usuario: u });
                            }}
                          >
                            Remover
                          </Button>
                        </div>
                      </TableCell>
                    </TableRow>
                  ))}
                </TableBody>
              </Table>
            </DesktopTable>
          }
          mobile={usuarios.map((u) => (
            <MobileCard key={u.id}>
              <button type="button" className="mb-2 w-full text-left font-semibold" onClick={() => abrirDetalhe(u)}>
                {u.nome}
              </button>
              <CardField label="E-mail">{u.email}</CardField>
              <CardField label="Perfil">
                <StatusBadge status={u.perfil} />
              </CardField>
              <CardField label="Status">
                <StatusBadge status={u.status} />
              </CardField>
              <div className="mt-3 flex flex-wrap gap-2">
                <Button
                  type="button"
                  className="h-8 flex-1 rounded-[4px] bg-primary text-xs text-primary-foreground hover:bg-[#C55A32]"
                  onClick={() => {
                    setErro(null);
                    setPainel({ tipo: "editar", usuario: u });
                  }}
                >
                  Editar
                </Button>
                {podeAlterarSenha ? (
                  <Button
                    type="button"
                    variant="outline"
                    className="h-8 flex-1 rounded-[4px] text-xs"
                    onClick={() => {
                      setErro(null);
                      setPainel({ tipo: "senha", usuario: u });
                    }}
                  >
                    Senha
                  </Button>
                ) : null}
                <Button
                  type="button"
                  className="h-8 flex-1 rounded-[4px] bg-[#E74C3C] text-xs text-white hover:bg-[#C0392B]"
                  onClick={() => {
                    setErro(null);
                    setPainel({ tipo: "excluir", usuario: u });
                  }}
                >
                  Remover
                </Button>
              </div>
            </MobileCard>
          ))}
        />
      )}
      <p className="mt-3 text-xs text-muted-foreground">{total} usuário(s)</p>

      <Dialog open={painel !== null} onOpenChange={(aberto) => { if (!aberto) fechar(); }}>
        {painel?.tipo === "criar" ? (
          <DialogContent>
            <FormularioIncluirUsuario
              clienteId={clienteId}
              erro={erro}
              pending={pending}
              onCancelar={fechar}
              onCriar={onCriar}
            />
          </DialogContent>
        ) : null}

        {painel?.tipo === "detalhe" ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">{painel.usuario.nome}</DialogTitle>
              <DialogDescription className="pl-4">Detalhes do usuário do locador.</DialogDescription>
            </DialogHeader>
            <dl className="grid gap-3 px-6 py-4 sm:grid-cols-2">
              <CampoDetalhe rotulo="Nome" valor={painel.usuario.nome} />
              <CampoDetalhe rotulo="E-mail" valor={painel.usuario.email} />
              <CampoDetalhe rotulo="CPF" valor={formatarCpfCnpj(painel.usuario.cpf)} />
              <CampoDetalhe rotulo="Telefone" valor={painel.usuario.telefone ?? "—"} />
              <CampoDetalhe rotulo="Perfil" valor={<StatusBadge status={painel.usuario.perfil} />} />
              <CampoDetalhe rotulo="Status" valor={<StatusBadge status={painel.usuario.status} />} />
              <CampoDetalhe rotulo="Último login" valor={formatarDataHora(painel.usuario.ultimoLogin)} />
            </dl>
            <DialogFooter>
              <Button
                type="button"
                className="h-9 rounded-[4px] bg-[#E74C3C] px-4 text-white hover:bg-[#C0392B]"
                onClick={() => setPainel({ tipo: "excluir", usuario: painel.usuario })}
              >
                Remover
              </Button>
              {podeAlterarSenha ? (
                <Button
                  type="button"
                  variant="outline"
                  className="h-9 rounded-[4px] px-4"
                  onClick={() => {
                    setErro(null);
                    setPainel({ tipo: "senha", usuario: painel.usuario });
                  }}
                >
                  Alterar senha
                </Button>
              ) : null}
              <Button
                type="button"
                className="h-9 rounded-[4px] px-4"
                onClick={() => {
                  setErro(null);
                  setPainel({ tipo: "editar", usuario: painel.usuario });
                }}
              >
                Editar
              </Button>
            </DialogFooter>
          </DialogContent>
        ) : null}

        {painel?.tipo === "senha" ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">Alterar senha</DialogTitle>
              <DialogDescription className="pl-4">
                Defina uma nova senha para {painel.usuario.nome} ({painel.usuario.email}). A senha vale para
                todos os locadores vinculados a esta pessoa.
              </DialogDescription>
            </DialogHeader>
            <form
              className="flex flex-col gap-4 px-6 py-4"
              onSubmit={(ev) => {
                ev.preventDefault();
                void onAlterarSenha(painel.usuario, new FormData(ev.currentTarget));
              }}
            >
              <Campo rotulo="Nova senha" htmlFor="novaSenha">
                <Input
                  id="novaSenha"
                  name="novaSenha"
                  type="password"
                  required
                  minLength={10}
                  autoComplete="new-password"
                  className="h-10 rounded-[4px]"
                />
                <p className="mt-1 text-xs text-muted-foreground">
                  Mínimo 10 caracteres, com maiúscula, minúscula, número e símbolo.
                </p>
              </Campo>
              <Campo rotulo="Confirmar senha" htmlFor="confirmacao">
                <Input
                  id="confirmacao"
                  name="confirmacao"
                  type="password"
                  required
                  minLength={10}
                  autoComplete="new-password"
                  className="h-10 rounded-[4px]"
                />
              </Campo>
              <AlertaErro mensagem={erro} />
              <DialogFooter className="border-0 px-0 pb-0">
                <Button
                  type="button"
                  variant="secondary"
                  className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
                  onClick={() => {
                    setErro(null);
                    setPainel({ tipo: "detalhe", usuario: painel.usuario });
                  }}
                >
                  Cancelar
                </Button>
                <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-4">
                  Salvar senha
                </Button>
              </DialogFooter>
            </form>
          </DialogContent>
        ) : null}

        {painel?.tipo === "editar" ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">Editar usuário</DialogTitle>
              <DialogDescription className="pl-4">O CPF não pode ser alterado.</DialogDescription>
            </DialogHeader>
            <form
              className="flex flex-col gap-4 px-6 py-4"
              onSubmit={(ev) => {
                ev.preventDefault();
                void onEditar(painel.usuario, new FormData(ev.currentTarget));
              }}
            >
              <CamposUsuario modo="editar" usuario={painel.usuario} />
              <AlertaErro mensagem={erro} />
              <DialogFooter className="border-0 px-0 pb-0">
                <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                  Cancelar
                </Button>
                <Button type="submit" disabled={pending} className="h-9 rounded-[4px] px-4">
                  Salvar
                </Button>
              </DialogFooter>
            </form>
          </DialogContent>
        ) : null}

        {painel?.tipo === "excluir" ? (
          <DialogContent>
            <DialogHeader>
              <DialogTitle className="pl-4">Remover usuário</DialogTitle>
              <DialogDescription className="pl-4">
                {painel.usuario.nome} será desativado neste locador (não poderá mais atuar aqui). A identidade
                permanece se ele estiver em outros locadores.
              </DialogDescription>
            </DialogHeader>
            <div className="px-6 py-2">
              <AlertaErro mensagem={erro} />
            </div>
            <DialogFooter>
              <Button type="button" variant="secondary" className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]" onClick={fechar}>
                Cancelar
              </Button>
              <Button
                type="button"
                disabled={pending}
                className="h-9 rounded-[4px] bg-[#E74C3C] px-4 text-white hover:bg-[#C0392B]"
                onClick={() => void onRemover(painel.usuario)}
              >
                Remover
              </Button>
            </DialogFooter>
          </DialogContent>
        ) : null}
      </Dialog>
    </div>
  );
}

function statusDoForm(valor: FormDataEntryValue | null): AtualizacaoUsuarioInput["status"] {
  if (valor === "Inativo" || valor === "Bloqueado") return valor;
  return "Ativo";
}

type ModoInclusao = "novo" | "existente";
type EstadoVinculo = "buscando" | "novo" | "existente" | "duplicado" | "nao-encontrado" | null;

function FormularioIncluirUsuario({
  clienteId,
  erro,
  pending,
  onCancelar,
  onCriar,
}: {
  clienteId: string;
  erro: string | null;
  pending: boolean;
  onCancelar: () => void;
  onCriar: (
    form: FormData,
    vinculandoExistente: boolean,
    identidade?: { nome: string; email: string; telefone: string | null } | null,
  ) => Promise<void>;
}) {
  const [modoInclusao, setModoInclusao] = useState<ModoInclusao>("novo");
  const [vinculo, setVinculo] = useState<EstadoVinculo>(null);
  const [existente, setExistente] = useState<{
    nome: string;
    email: string;
    telefone: string | null;
  } | null>(null);

  const vinculando = modoInclusao === "existente";
  const usuarioExistente = vinculo === "existente";
  const podeEnviar =
    !pending &&
    vinculo !== "duplicado" &&
    vinculo !== "buscando" &&
    vinculo !== "nao-encontrado" &&
    (!vinculando || usuarioExistente);

  return (
    <>
      <DialogHeader>
        <DialogTitle className="pl-4">Incluir usuário</DialogTitle>
        <DialogDescription className="pl-4">
          Cadastre uma pessoa nova ou vincule alguém que já usa o sistema em outro cliente. O CPF identifica a
          pessoa.
        </DialogDescription>
      </DialogHeader>
      <form
        className="flex flex-col gap-4 px-6 py-4"
        onSubmit={(ev) => {
          ev.preventDefault();
          if (!podeEnviar) return;
          void onCriar(new FormData(ev.currentTarget), usuarioExistente, existente);
        }}
      >
        <div className="grid grid-cols-2 gap-2 rounded-[4px] bg-[#F5F5F5] p-1 dark:bg-input/30">
          <button
            type="button"
            className={cn(
              "h-9 rounded-[4px] text-sm font-medium transition-colors",
              modoInclusao === "novo"
                ? "bg-white text-[#2C3E50] shadow-sm dark:bg-background dark:text-foreground"
                : "text-muted-foreground hover:text-foreground",
            )}
            onClick={() => {
              setModoInclusao("novo");
              setVinculo(null);
              setExistente(null);
            }}
          >
            Novo usuário
          </button>
          <button
            type="button"
            className={cn(
              "h-9 rounded-[4px] text-sm font-medium transition-colors",
              modoInclusao === "existente"
                ? "bg-white text-[#2C3E50] shadow-sm dark:bg-background dark:text-foreground"
                : "text-muted-foreground hover:text-foreground",
            )}
            onClick={() => {
              setModoInclusao("existente");
              setVinculo(null);
              setExistente(null);
            }}
          >
            Já cadastrado
          </button>
        </div>

        <CamposUsuario
          modo="criar"
          clienteId={clienteId}
          modoInclusao={modoInclusao}
          vinculo={vinculo}
          existente={existente}
          onVinculoChange={(proximo, dados) => {
            setVinculo(proximo);
            setExistente(dados);
          }}
        />
        <AlertaErro mensagem={erro} />
        <DialogFooter className="border-0 px-0 pb-0">
          <Button
            type="button"
            variant="secondary"
            className="h-9 rounded-[4px] bg-[#95A5A6] text-white hover:bg-[#7F8C8D]"
            onClick={onCancelar}
          >
            Cancelar
          </Button>
          <Button type="submit" disabled={!podeEnviar} className="h-9 rounded-[4px] px-4">
            {usuarioExistente ? "Vincular" : "Cadastrar"}
          </Button>
        </DialogFooter>
      </form>
    </>
  );
}

function CamposUsuario({
  modo,
  usuario,
  clienteId,
  modoInclusao = "novo",
  vinculo: vinculoControlado,
  existente: existenteControlado,
  onVinculoChange,
}: {
  modo: "criar" | "editar";
  usuario?: Usuario;
  clienteId?: string;
  modoInclusao?: ModoInclusao;
  vinculo?: EstadoVinculo;
  existente?: { nome: string; email: string; telefone: string | null } | null;
  onVinculoChange?: (
    vinculo: EstadoVinculo,
    existente: { nome: string; email: string; telefone: string | null } | null,
  ) => void;
}) {
  const [vinculoInterno, setVinculoInterno] = useState<EstadoVinculo>(null);
  const [existenteInterno, setExistenteInterno] = useState<{
    nome: string;
    email: string;
    telefone: string | null;
  } | null>(null);
  const [cpfMascarado, setCpfMascarado] = useState(usuario?.cpf ?? "");
  const [telefoneMascarado, setTelefoneMascarado] = useState(usuario?.telefone ?? "");

  const vinculo = onVinculoChange ? (vinculoControlado ?? null) : vinculoInterno;
  const existente = onVinculoChange ? (existenteControlado ?? null) : existenteInterno;
  const vinculando = modo === "criar" && modoInclusao === "existente";

  function definirVinculo(
    proximo: EstadoVinculo,
    dados: { nome: string; email: string; telefone: string | null } | null,
  ) {
    if (onVinculoChange) onVinculoChange(proximo, dados);
    else {
      setVinculoInterno(proximo);
      setExistenteInterno(dados);
    }
  }

  useEffect(() => {
    if (existente?.telefone) setTelefoneMascarado(existente.telefone);
  }, [existente]);

  useEffect(() => {
    if (modo !== "criar") return;
    setCpfMascarado("");
    setTelefoneMascarado("");
    definirVinculo(null, null);
    // eslint-disable-next-line react-hooks/exhaustive-deps -- reset ao trocar modo de inclusão
  }, [modoInclusao]);

  async function consultarCpf(valor: string) {
    if (modo !== "criar" || !clienteId) return;
    const cpf = valor.replace(/\D/g, "");
    if (cpf.length !== 11) {
      definirVinculo(null, null);
      return;
    }
    definirVinculo("buscando", null);
    try {
      const achado = await bff.usuarioPorCpf(clienteId, cpf);
      if (!achado) {
        definirVinculo(vinculando ? "nao-encontrado" : "novo", null);
        return;
      }
      if (achado.jaNoCliente) {
        definirVinculo("duplicado", null);
        return;
      }
      definirVinculo("existente", {
        nome: achado.nome,
        email: achado.email,
        telefone: achado.telefone,
      });
    } catch {
      definirVinculo(null, null);
    }
  }

  const identidadeBloqueada = modo === "editar" || vinculo === "existente";

  return (
    <>
      {vinculo === "existente" ? (
        <p className="rounded-[4px] bg-[#d1ecf1] px-3 py-2 text-sm text-[#0c5460]">
          {vinculando
            ? "Usuário encontrado. Escolha o perfil neste locador — e-mail e senha atuais são mantidos."
            : "Este CPF já possui cadastro. Vamos vinculá-lo a este locador com o perfil escolhido — a senha e o e-mail atuais são mantidos."}
        </p>
      ) : null}
      {vinculo === "duplicado" ? (
        <p className="rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
          Já existe um usuário com este CPF neste locador.
        </p>
      ) : null}
      {vinculo === "nao-encontrado" ? (
        <p className="rounded-[4px] bg-[#fff3cd] px-3 py-2 text-sm text-[#856404]" role="alert">
          Nenhum usuário com este CPF. Use a aba &quot;Novo usuário&quot; para cadastrar a pessoa.
        </p>
      ) : null}
      <div className="grid gap-4 sm:grid-cols-2">
        {!vinculando || vinculo === "existente" ? (
          <>
            <Campo rotulo="Nome" htmlFor="nome">
              <Input
                id="nome"
                name="nome"
                required
                defaultValue={existente?.nome ?? usuario?.nome}
                readOnly={vinculo === "existente"}
                key={`nome-${existente?.nome ?? usuario?.nome ?? "novo"}`}
                className="h-10 rounded-[4px]"
              />
            </Campo>
            <Campo rotulo="E-mail" htmlFor="email">
              <Input
                id="email"
                name="email"
                type="email"
                required={vinculo !== "existente"}
                defaultValue={existente?.email ?? usuario?.email}
                readOnly={vinculo === "existente"}
                key={`email-${existente?.email ?? usuario?.email ?? "novo"}`}
                className="h-10 rounded-[4px]"
              />
            </Campo>
          </>
        ) : null}
        <Campo rotulo="CPF" htmlFor="cpf">
          <Input
            id="cpf"
            name="cpf"
            required={modo === "criar"}
            value={cpfMascarado}
            onChange={(e) => {
              const mascarado = mascaraCpfCnpj(e.target.value);
              setCpfMascarado(mascarado);
              const digitos = mascarado.replace(/\D/g, "");
              if (digitos.length === 11) void consultarCpf(mascarado);
              else definirVinculo(null, null);
            }}
            disabled={modo === "editar"}
            onBlur={(ev) => void consultarCpf(ev.target.value)}
            className="h-10 rounded-[4px]"
            placeholder={vinculando ? "Informe o CPF do usuário" : "Obrigatório"}
            autoFocus={vinculando}
          />
        </Campo>
        {!vinculando || vinculo === "existente" ? (
          <Campo rotulo="Telefone" htmlFor="telefone">
            <Input
              id="telefone"
              name="telefone"
              value={telefoneMascarado}
              onChange={(e) => setTelefoneMascarado(mascaraTelefone(e.target.value))}
              readOnly={identidadeBloqueada && modo === "criar"}
              className="h-10 rounded-[4px]"
            />
          </Campo>
        ) : null}
        {!vinculando || vinculo === "existente" ? (
          <Campo rotulo="Perfil" htmlFor="perfil">
            <select
              id="perfil"
              name="perfil"
              defaultValue={usuario?.perfil === "Gestor" ? "Gestor" : "Analista"}
              className={selectClass}
            >
              {PERFIS.map((p) => (
                <option key={p} value={p}>
                  {p}
                </option>
              ))}
            </select>
          </Campo>
        ) : null}
        {modo === "editar" ? (
          <Campo rotulo="Status" htmlFor="status">
            <select id="status" name="status" defaultValue={usuario?.status ?? "Ativo"} className={selectClass}>
              {STATUS.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>
          </Campo>
        ) : vinculo === "existente" ? (
          <p className="text-sm text-muted-foreground sm:col-span-1">
            Senha não é solicitada: o usuário já entra com o e-mail e a senha atuais.
          </p>
        ) : !vinculando ? (
          <Campo rotulo="Senha" htmlFor="senha">
            <Input
              id="senha"
              name="senha"
              type="password"
              required
              minLength={10}
              autoComplete="new-password"
              className="h-10 rounded-[4px]"
            />
            <p className="mt-1 text-xs text-muted-foreground">
              Mínimo 10 caracteres, com maiúscula, minúscula, número e símbolo.
            </p>
          </Campo>
        ) : null}
      </div>
    </>
  );
}

function Campo({ rotulo, htmlFor, children }: { rotulo: string; htmlFor: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-1.5">
      <Label htmlFor={htmlFor} className="text-[#333] dark:text-foreground">
        {rotulo}
      </Label>
      {children}
    </div>
  );
}

function CampoDetalhe({ rotulo, valor }: { rotulo: string; valor: ReactNode }) {
  return (
    <div>
      <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">{rotulo}</dt>
      <dd className="mt-1 text-sm">{valor}</dd>
    </div>
  );
}

function AlertaErro({ mensagem }: { mensagem: string | null }) {
  if (!mensagem) return null;
  return (
    <p className="rounded-[4px] bg-[#f8d7da] px-3 py-2 text-sm text-[#721c24]" role="alert">
      {mensagem}
    </p>
  );
}
