import React, { useState, useRef, useEffect } from "react"
import { addPropertyControls, ControlType } from "framer"
import { motion } from "framer-motion"

interface Gta5LauncherVideoHeroProps {
  title: string; subtitle: string; videoUrl: string; posterUrl: string
  accentColor: string; secondColor: string; downloadUrl: string; serverIp: string
  onlinePlayers: number; showHud: boolean; autoPlay: boolean; muted: boolean
  loop: boolean; glowEffect: boolean; style?: React.CSSProperties
}

/**
 * @framerSupportedLayoutWidth any-prefer-fixed
 * @framerSupportedLayoutHeight any-prefer-fixed
 */
export default function Gta5LauncherVideoHero(props: Gta5LauncherVideoHeroProps) {
  const {
    title = "GTA 5 RAGECOOP LAUNCHER",
    subtitle = "Бесшовный мультиплеер и кооператив без ограничений",
    videoUrl = "https://assets.mixkit.co/videos/preview/mixkit-night-city-traffic-timelapse-4054-large.mp4",
    posterUrl = "https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=1600&q=80",
    accentColor = "#10B981",
    secondColor = "#8B5CF6",
    downloadUrl = "https://github.com/santiyastudio-lgtm/GTA5RageCoopLauncher/releases",
    serverIp = "play.ragecoop.ru:4499",
    onlinePlayers = 128,
    showHud = true,
    autoPlay = true,
    muted = true,
    loop = true,
    glowEffect = true,
    style,
  } = props

  const [isPlaying, setIsPlaying] = useState(autoPlay)
  const [isMuted, setIsMuted] = useState(muted)
  const [isCopied, setIsCopied] = useState(false)
  const [isHovered, setIsHovered] = useState(false)
  const videoRef = useRef<HTMLVideoElement>(null)

  useEffect(() => {
    if (videoRef.current) {
      if (isPlaying) {
        videoRef.current.play().catch(() => setIsPlaying(false))
      } else {
        videoRef.current.pause()
      }
    }
  }, [isPlaying])


  const togglePlay = () => setIsPlaying(prev => !prev)
  const toggleMute = () => {
    if (videoRef.current) {
      videoRef.current.muted = !isMuted
      setIsMuted(!isMuted)
    }
  }

  const copyServerIp = () => {
    if (typeof navigator !== 'undefined' && navigator.clipboard) {
      navigator.clipboard.writeText(serverIp)
      setIsCopied(true)
      setTimeout(() => setIsCopied(false), 2000)
    }
  }

  return (
    <div
      style={{
        position: "relative",
        width: "100%",
        minHeight: "560px",
        height: "100%",
        borderRadius: "24px",
        overflow: "hidden",
        backgroundColor: "#090D16",
        fontFamily: "'Inter', -apple-system, BlinkMacSystemFont, sans-serif",
        color: "#FFFFFF",
        boxShadow: glowEffect
          ? `0 20px 50px -10px ${accentColor}33, 0 0 0 1px rgba(255, 255, 255, 0.1)`
          : "0 10px 30px rgba(0,0,0,0.5)",
        display: "flex",
        flexDirection: "column",
       -justifyContent: "space-between",
        ...style,
      }}
      onMouseEnter=() => setIsHovered(true)
      onMouseLeave=() => setIsHovered(false)
    >
      <video
        ref={videoRef}
        src={videoUrl}
        poster={posterUrl}
        autoPlay=true
        muted={isMuted}
        loop=true
        playsInline
        style={{
          position: "absolute",
          top: 0,
          left: 0,
          width: "100%",
          height: "100%",
          objectFit: "cover",
          zIndex: 0,
          opacity: 0.65,
          transition: "transform 0.7s cubic-bezier(0.16, 1, 0.3, 1)",
          transform: isHovered ? "scale(1.03)" : "scale(1)",
        }}
      />


      <div
        style={{
          position: "absolute",
          inset: 0,
          background:
            "linear-gradient(180deg, rgba(9,13,22,0.85) 0%, rgba(9,13,22,0.3) 40%, rgba(9,13,22,0.95) 100%)",
          zIndex: 1,
          pointerEvents: "none"
        }}
      />
      <div style={{ position: "absolute", inset: 0, background: `radial-gradient(circle at 80% 20%, ${secondColor}25 0%, transparent 60%), radial-gradient(circle at 20% 80%, ${accentColor}20 0%, transparent 60%)`, zIndex: 1, pointerEvents: "none" }} />

      {showHud && (
        <motion.div initial={{ opacity: 0, y: -20 }} animate={{ opacity: 1, y: 0 }} style={{ position: "relative", zIndex: 2, padding: "24px 32px", display: "flex", justifyContent: "space-between", alignItems: "center", backdropFilter: "blur(12px)", backgroundColor: "rgba(15, 23, 42, 0.4)", borderBottom: "1px solid rgba(255, 255, 255, 0.08)" }}>
          <div style={{ display: "flex", alignItems: "center", gap: "12px" }}>
            <div style={{ width: "40px", height: "40px", borderRadius: "10px", background: `linear-gradient(135deg, ${accentColor}, ${secondColor})`, display: "flex", alignItems: "center", justifyContent: "center", fontWeight: 900, fontSize: "18px", boxShadow: `0 0 15px ${accentColor}80` }}>V</div>
            <div><div style={{ fontWeight: 800, fontSize: "16px", letterSpacing: "0.5px" }}>RAGECOOP</div><div style={{ fontSize: "11px", color: "rgba(255,255,255,0.6)", fontWeight: 500 }}>STANDALONE LAUNCHER</div></div>
          </div>
          <div style={{ display: "flex", alignItems: "center", gap: "16px" }}>
            <div style={{ display: "flex", alignItems: "center", gap: "8px", padding: "6px 14px", borderRadius: "999px", backgroundColor: "rgba(16, 185, 129, 0.15)", border: "1px solid rgba(16, 185, 129, 0.3)", fontSize: "13px", fontWeight: 600, color: "#34D399" }}>
              <span style={{ width: "8px", height: "8px", borderRadius: "50%", backgroundColor: "#10B981", boxShadow: "0 0 8px #10B981" }} />
              {onlinePlayers} ИГРОКОВ ОНЛАЙН
            </div>
            <button onClick={toggleMute} style={{ background: "rgba(255,255,255,0.1)", border: "1px solid rgba(255,255,255,0.15)", borderRadius: "10px", padding: "8px 12px", color: "#FFFFFF", cursor: "pointer", fontSize: "12px", fontWeight: 600, display: "flex", alignItems: "center", gap: "6px" }}>
              {isMuted ? "🔐 ЗВУК В�*КЛ" : "🔊 ЕВУК ВКЛ"}
            </button>
          </div>
        </motion.div>
      )}

      <div style={{ position: "relative", zIndex: 2, padding: "40px 32px", maxWidth: "700px" }}>
        <motion.div initial={{ opacity: 0, y: 20 }} animate={{ opacity: 1, y: 0 }} transition={{ duration: 0.6, delay: 0.1 }}>
          <div style={{ display: "inline-flex", alignItems: "center", gap: "6px", fontSize: "12px", fontWeight: 700, textTransform: "uppercase", letterSpacing: "1.5px", color: accentColor, marginBottom: "12px" }}>
            ★ ОФИЦИАЛЬНЫЙ РЕЛИЗ 2.0
          </div>
          <h1 style={{ fontSize: "44px", lineHeight: 1.1, fontWeight: 900, margin: "0 0 16px 0", letterSpacing: "-0.5px", textShadow: "0 2px 20px rgba(0,0,0,0.8)" }}>
            {title}
          </h1>
          <p style={{ fontSize: "16px", lineHeight: 1.6, color: "rgba(255, 255, 255, 0.75)", margin: "0 0 28px 0", maxWidth: "540px" }}>
            {subtitle}
          </p>
          <div style={{ display: "flex", flexWrap: "wrap", gap: "16px", alignItems: "center" }}>
            <motion.a href={downloadUrl} target="_blank" rel="noreferrer" whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.98 }} style={{ background: `linear-gradient(135deg, ${accentColor}, #059669)`, color: "#FFFFFF", padding: "14px 28px", borderRadius: "12px", fontWeight: 800, fontSize: "15px", textDecoration: "none", display: "inline-flex", alignItems: "center", gap: "10px", boxShadow: `0 10px 25px -5px ${accentColor}80` }}>
              СКАЧАТЬ ЛА-ҏНЧЕР (.EXE)
            </motion.a>
            <motion.button onClick={copyServerIp} whileHover={{ scale: 1.04 }} whileTap={{ scale: 0.98 }} style={{ background: "rgba(255, 255, 255, 0.08)", border: "1px solid rgba(255, 255, 255, 0.2)", backdropFilter: "blur(10px)", color: "#FFFFFF", padding: "14px 22px", borderRadius: "12px", fontWeight: 700, fontSize: "14px", cursor: "pointer", display: "inline-flex", alignItems: "center", gap: "8px" }}>
              {isCopied ? "✓
 IP СКОПИРОВАН!" : `ПОДКЛЮЧИТЬСПZ ${serverIp}`}
            </motion.button>
            <motion.button onClick={togglePlay} whileHover={{ scale: 1.1 }} whileTap={{ scale: 0.95 }} style={{ width: "48px", height: "48px", borderRadius: "50%", background: "rgba(255,255,255,0.15)", border: "1px solid rgba(255,255,255,0.25)", backdropFilter: "blur(10px)", display: "flex", alignItems: "center", justifyContent: "center", color: "#FFFFFF", cursor: "pointer", fontSize: "16px" }}>
              {isPlaying ? "✘" : "▶"}
            </motion.button>
          </div>
        </motion.div>
      </div>

      <div style={{ position: "relative", zIndex: 2, padding: "16px 32px", display: "flex", justifyContent: "space-between", alignItems: "center", fontSize: "12px", color: "rgba(255, 255, 255, 0.5)", borderTop: "1px solid rgba(255, 255, 255, 0.06)" }}>
        <div>Встроенные моды: ScriptHookV • ScriptHookVDOtNet • RageCoop v1.1</div>
        <div>Туннели: Playit.gg • Radmin VPN • ZeroTier • Tailscale</div>
      </div>
    </div>
  )
}

addPropertyControls(Gta5LauncherVideoHero, {
  title: {
    type: ControlType.String,
    title: "�%�головок",
    defaultValue: "GTA 5 RAGECOOP LAUNCHER",
  },
  subtitle: {
    type: ControlType.String,
    title: "Подзаголовок",
    defaultValue: "Бесшовный мультиплеер и кооператив без ограничений",
  },
  videoUrl: {
    type: ControlType.String,
    title: "URL Видео",
    defaultValue: "https://assets.mixkit.co/videos/preview/mixkit-night-city-traffic-timelapse-4054-large.mp4",
  },
  posterUrl: {
    type: ControlType.String,
    title: "Постер превью",
    defaultValue: "https://images.unsplash.com/photo-1542751371-adc38448a05e?auto=format&fit=crop&w=1600&q=80",
  },
  accentColor: {
    type: ControlType.Color,
    title: "Акцентный цвет",
    defaultValue: "#10B981",
  },
  secondColor: {
    type: ControlType.Color,
    title: "Второй цвет",
    defaultValue: "#8B5CF6",
  },
  serverIp: {
    type: ControlType.String,
    title: "IP Сервера",
    defaultValue: "play.ragecoop.ru:4499",
  },
  onlinePlayers: {
    type: ControlType.Number,
    title: "Игроков онлайн",
    defaultValue: 128,
    min: 0,
    max: 2000,
  },
  downloadUrl: {
    type: ControlType.String,
    title: "Ссылка на скачивание",
    defaultValue: "https://github.com/santiyastudio-lgtm/GTA5RageCoopLauncher/releases",
  },
  autoPlay: {
    type: ControlType.Boolean,
    title: "Автовоспроизведение",
    defaultValue: true,
  },
  muted: {
    type: ControlType.Boolean,
    title: "Без звука",
    defaultValue: true,
  },
  glowEffect: {
    type: ControlType.Boolean,
    title: "Неоновое свечение",
    defaultValue: true,
  },
  showHud: {
    type: ControlType.Boolean,
    title: "Показывать HUD",
    defaultValue: true,
  },
})
