import Image from "next/image";
import { cn } from "@/lib/utils";

type LogoProps = {
  className?: string;
  compact?: boolean;
  /**
   * `light` — fundo claro (header/login): logo original (navy + L laranja).
   * `dark` — fundo escuro do painel: wordmark branco anexado.
   * `orange` — fundo escuro de marketing (hero/cadastro): logo laranja.
   */
  surface?: "light" | "dark" | "orange";
};

export function Logo({ className, compact = false, surface = "light" }: LogoProps) {
  const onDark = surface === "dark" || surface === "orange";
  const src =
    surface === "dark"
      ? "/lunno-logo-white.png"
      : surface === "orange"
        ? "/lunno-logo-orange.png"
        : "/lunno-logo.png";
  const width = compact ? 112 : surface === "dark" ? 200 : onDark ? 200 : 152;
  const height = compact ? 28 : surface === "dark" ? 47 : onDark ? 52 : 38;

  return (
    <div className={cn("flex items-center", className)}>
      <Image
        src={src}
        alt="Lunno"
        width={width}
        height={height}
        className={cn(
          "h-auto w-auto object-contain",
          compact ? "max-h-7" : onDark ? "max-h-12" : "max-h-9",
        )}
        priority
      />
    </div>
  );
}
