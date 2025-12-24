import { useEffect } from "react";

declare global {
  interface Window {
    checkout: any;
  }
}

export default function App() {
  useEffect(() => {
    async function initCheckout() {
      // 1️⃣ Load Flitt assets
      const script = document.createElement("script");
      script.src = "https://pay.flitt.com/latest/checkout-vue/checkout.js";
      script.async = true;

      const css = document.createElement("link");
      css.rel = "stylesheet";
      css.href = "https://pay.flitt.com/latest/checkout-vue/checkout.css";

      document.head.appendChild(css);
      document.body.appendChild(script);

      // 2️⃣ Wait for SDK
      await new Promise<void>((resolve) => {
        script.onload = () => resolve();
      });

      // 3️⃣ Ask backend for REAL token
      const res = await fetch("https://localhost:7157/api/flitt/create-token", {
        method: "POST",
      });

      if (!res.ok) {
        throw new Error("Failed to create payment token");
      }

      const data = await res.json();
      const token = data.token ?? data.response?.token;

      if (!token) {
        throw new Error("Token not found in backend response");
      }

      // 4️⃣ Render embedded checkout
      window.checkout("#checkout-container", {
        options: {
          methods: ["card"],
          full_screen: false,
          theme: {
            type: "dark",
            preset: "nude_pink",
          },
          show_email: true,
        },
        params: {
          token,
        },
      });
    }

    initCheckout().catch(console.error);
  }, []);

  return (
    <div
      style={{
        maxWidth: 420,
        margin: "40px auto",
        fontFamily: "sans-serif",
      }}
    >
      <h1>Flitt Embedded Demo</h1>

      <div
        id="checkout-container"
        style={{
          border: "1px solid #ddd",
          borderRadius: 8,
          padding: 12,
        }}
      />
    </div>
  );
}
