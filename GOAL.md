İlk görev: Kıyı Konseyi'ne kuraklık ekleyin. Her üçüncü turda hasat 3 azalır.
Codex kuralı uygulasın, Claude tur başlamadan önce uyarıyı ve hasat tahminini göstersin.
Ortak arayüz: rules.js defines window.start(), window.step(state,action) returning NEW state.
view.js defines window.render(state,dispatch) using #app. Plain browser JS, no modules.
index.html handles restart and dispatch. Preserve action names and existing state fields.
