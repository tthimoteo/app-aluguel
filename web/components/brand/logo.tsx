import Image from "next/image";
import { cn } from "@/lib/utils";

type LogoProps = {
  className?: string;
  compact?: boolean;
  /** `dark` = fundo escuro (ex.: sidebar); `light` = fundo claro (header/login). */
  surface?: "light" | "dark";
};

export function Logo({ className, compact = false, surface = "light" }: LogoProps) {
  const src = surface === "dark" ? "/lunno-logo-badge.png" : "/lunno-logo.png";
  const width = compact ? 112 : 152;
  const height = compact ? 28 : 38;

  return (
    <div className={cn("flex items-center", className)}>
      <Image
        src={src}
        alt="Lunno"
        width={width}
        height={height}
        className={cn(
          "h-auto w-auto object-contain",
          compact ? "max-h-7" : "max-h-9",
          surface === "dark" && "rounded-[4px]",
        )}
        priority
      />
    </div>
  );
}
