// Interface languages. Pure: shared by Windows, Linux and macOS.
// Every entry lists the text in the order of Codes.
using System;
using System.Collections.Generic;

namespace HappKs {

public static partial class L {
    public static readonly string[] Codes = { "ru", "en", "uk", "zh", "es", "pt", "de", "fr", "it", "tr", "pl", "ja", "ko", "id", "vi" };
    public static readonly string[] Names = { "Русский", "English", "Українська", "中文", "Español", "Português", "Deutsch", "Français",
                                              "Italiano", "Türkçe", "Polski", "日本語", "한국어", "Bahasa Indonesia", "Tiếng Việt" };
    static readonly Dictionary<string, string[]> D = new Dictionary<string, string[]>();
    static int cur = 1;

    static L() { Screens1(); Screens2(); Messages(); Info(); }

    public static string Lang {
        get { return Codes[cur]; }
        set { int i = Array.IndexOf(Codes, Norm(value)); cur = i < 0 ? 1 : i; }
    }

    /// "ru-RU", "zh_CN.UTF-8", "pt-BR" -> supported code; anything else -> English.
    public static string Norm(string culture) {
        string c = (culture ?? "").Trim().ToLowerInvariant();
        if (c.Length >= 2) c = c.Substring(0, 2);
        if (c == "be" || c == "kk" || c == "ky" || c == "uz" || c == "tg") c = "ru";
        if (c == "ms") c = "id";
        return Array.IndexOf(Codes, c) >= 0 ? c : "en";
    }

    public static string T(string key, params object[] args) {
        string[] t;
        if (!D.TryGetValue(key, out t)) return key;
        string s = t[cur] ?? t[1];
        return args == null || args.Length == 0 ? s : string.Format(s, args);
    }

    public static bool Complete(out string missing) {
        foreach (var kv in D) if (kv.Value.Length != Codes.Length) { missing = kv.Key; return false; }
        missing = null; return true;
    }

    static void K(string key, params string[] t) { D[key] = t; }

    static void Screens1() {
        K("checking", "Проверяю…", "Checking…", "Перевіряю…", "正在检查…", "Comprobando…", "Verificando…", "Prüfe…", "Vérification…",
          "Controllo…", "Kontrol ediliyor…", "Sprawdzam…", "確認中…", "확인 중…", "Memeriksa…", "Đang kiểm tra…");
        K("turning_on", "Включаю…", "Turning on…", "Вмикаю…", "正在开启…", "Activando…", "Ativando…", "Schalte ein…", "Activation…",
          "Attivazione…", "Açılıyor…", "Włączam…", "オンにしています…", "켜는 중…", "Mengaktifkan…", "Đang bật…");
        K("turning_off", "Выключаю…", "Turning off…", "Вимикаю…", "正在关闭…", "Desactivando…", "Desativando…", "Schalte aus…", "Désactivation…",
          "Disattivazione…", "Kapatılıyor…", "Wyłączam…", "オフにしています…", "끄는 중…", "Menonaktifkan…", "Đang tắt…");
        K("updating", "Обновляю…", "Updating…", "Оновлюю…", "正在更新…", "Actualizando…", "Atualizando…", "Aktualisiere…", "Mise à jour…",
          "Aggiornamento…", "Güncelleniyor…", "Aktualizuję…", "更新しています…", "업데이트 중…", "Memperbarui…", "Đang cập nhật…");
        K("restoring", "Возвращаю интернет…", "Restoring internet…", "Повертаю інтернет…", "正在恢复网络…", "Restaurando internet…", "Restaurando a internet…",
          "Stelle Internet wieder her…", "Rétablissement d’Internet…", "Ripristino di Internet…", "İnternet geri getiriliyor…", "Przywracam internet…",
          "インターネットを戻しています…", "인터넷 복구 중…", "Memulihkan internet…", "Đang khôi phục Internet…");
        K("ok", "OK", "OK", "OK", "确定", "Aceptar", "OK", "OK", "OK", "OK", "Tamam", "OK", "OK", "확인", "OK", "OK");
        K("cancel", "Отмена", "Cancel", "Скасувати", "取消", "Cancelar", "Cancelar", "Abbrechen", "Annuler", "Annulla", "İptal", "Anuluj",
          "キャンセル", "취소", "Batal", "Hủy");
        K("language", "Язык", "Language", "Мова", "语言", "Idioma", "Idioma", "Sprache", "Langue", "Lingua", "Dil", "Język", "言語", "언어", "Bahasa", "Ngôn ngữ");

        K("t_protected", "Защищено", "Protected", "Захищено", "已保护", "Protegido", "Protegido", "Geschützt", "Protégé", "Protetto", "Korunuyor",
          "Chroniony", "保護中", "보호 중", "Terlindungi", "Đã bảo vệ");
        K("d_protected", "Трафик идёт только через VPN. Окно можно закрыть.",
          "Traffic goes only through the VPN. You can close this window.",
          "Трафік іде лише через VPN. Вікно можна закрити.",
          "流量只经过 VPN。可以关闭此窗口。",
          "El tráfico solo pasa por la VPN. Puedes cerrar esta ventana.",
          "O tráfego passa só pela VPN. Pode fechar esta janela.",
          "Der Verkehr läuft nur über das VPN. Das Fenster kann geschlossen werden.",
          "Le trafic passe uniquement par le VPN. Vous pouvez fermer cette fenêtre.",
          "Il traffico passa solo dalla VPN. Puoi chiudere questa finestra.",
          "Trafik yalnızca VPN üzerinden gidiyor. Bu pencereyi kapatabilirsiniz.",
          "Ruch idzie tylko przez VPN. Możesz zamknąć to okno.",
          "通信は VPN だけを通ります。このウィンドウは閉じてかまいません。",
          "트래픽은 VPN으로만 나갑니다. 이 창은 닫아도 됩니다.",
          "Lalu lintas hanya lewat VPN. Jendela ini boleh ditutup.",
          "Lưu lượng chỉ đi qua VPN. Bạn có thể đóng cửa sổ này.");
        K("t_lost", "VPN отключился", "VPN is down", "VPN відключився", "VPN 已断开", "La VPN se desconectó", "A VPN caiu", "VPN getrennt",
          "VPN déconnecté", "VPN disconnessa", "VPN bağlantısı koptu", "VPN rozłączony", "VPN が切断されました", "VPN 연결 끊김", "VPN terputus", "VPN đã ngắt");
        K("d_lost", "Интернет перекрыт, напрямую ничего не уходит. Когда Happ переподключится, связь вернётся сама.",
          "Internet is blocked, nothing leaks out directly. When Happ reconnects, the connection comes back by itself.",
          "Інтернет перекрито, напряму нічого не йде. Коли Happ перепідключиться, зв’язок повернеться сам.",
          "网络已阻断，没有流量直连外泄。Happ 重新连接后网络会自动恢复。",
          "Internet está bloqueado, nada sale directamente. Cuando Happ se reconecte, la conexión volverá sola.",
          "A internet está bloqueada, nada sai diretamente. Quando o Happ reconectar, a conexão volta sozinha.",
          "Internet ist gesperrt, nichts geht direkt raus. Sobald Happ neu verbindet, ist die Verbindung von selbst wieder da.",
          "Internet est bloqué, rien ne sort en direct. Quand Happ se reconnecte, la connexion revient toute seule.",
          "Internet è bloccato, nulla esce direttamente. Quando Happ si riconnette, la connessione torna da sola.",
          "İnternet engellendi, doğrudan hiçbir şey çıkmıyor. Happ yeniden bağlanınca bağlantı kendiliğinden gelir.",
          "Internet jest zablokowany, nic nie wychodzi bezpośrednio. Gdy Happ połączy się ponownie, połączenie wróci samo.",
          "インターネットは遮断され、直接には何も出ていきません。Happ が再接続すると自動で戻ります。",
          "인터넷이 차단되어 직접 나가는 트래픽이 없습니다. Happ가 다시 연결되면 자동으로 복구됩니다.",
          "Internet diblokir, tidak ada yang keluar langsung. Saat Happ tersambung lagi, koneksi kembali sendiri.",
          "Internet bị chặn, không có gì đi ra trực tiếp. Khi Happ kết nối lại, mạng sẽ tự trở lại.");
        K("t_off", "Защита выключена", "Protection is off", "Захист вимкнено", "保护已关闭", "Protección desactivada", "Proteção desativada",
          "Schutz ist aus", "Protection désactivée", "Protezione disattivata", "Koruma kapalı", "Ochrona wyłączona", "保護はオフです", "보호 꺼짐",
          "Perlindungan mati", "Bảo vệ đang tắt");
        K("t_old", "Работает старый Kill Switch", "An old Kill Switch is active", "Працює старий Kill Switch", "旧版 Kill Switch 正在运行",
          "Hay un Kill Switch antiguo activo", "Um Kill Switch antigo está ativo", "Ein alter Kill Switch ist aktiv", "Un ancien Kill Switch est actif",
          "È attivo un vecchio Kill Switch", "Eski bir Kill Switch çalışıyor", "Działa stary Kill Switch", "古い Kill Switch が動作中",
          "이전 Kill Switch가 작동 중", "Kill Switch lama masih aktif", "Kill Switch cũ đang chạy");
        K("t_broken", "Защита нарушена", "Protection is broken", "Захист порушено", "保护已被破坏", "Protección alterada", "Proteção comprometida",
          "Schutz gestört", "Protection altérée", "Protezione compromessa", "Koruma bozuldu", "Ochrona naruszona", "保護が崩れています",
          "보호가 손상됨", "Perlindungan rusak", "Bảo vệ bị phá vỡ");
        K("t_cant", "Нельзя включить", "Can’t turn on", "Не можна ввімкнути", "无法开启", "No se puede activar", "Não é possível ativar",
          "Einschalten nicht möglich", "Activation impossible", "Impossibile attivare", "Açılamıyor", "Nie można włączyć", "オンにできません",
          "켤 수 없음", "Tidak bisa diaktifkan", "Không thể bật");
        K("d_gpo", "Брандмауэром управляет групповая политика организации.", "The firewall is managed by your organization’s group policy.",
          "Брандмауером керує групова політика організації.", "防火墙由组织的组策略管理。",
          "El firewall lo gestiona la directiva de grupo de tu organización.", "O firewall é gerenciado pela política de grupo da organização.",
          "Die Firewall wird per Gruppenrichtlinie der Organisation verwaltet.", "Le pare-feu est géré par la stratégie de groupe de l’organisation.",
          "Il firewall è gestito dai criteri di gruppo dell’organizzazione.", "Güvenlik duvarı kuruluşun grup ilkesiyle yönetiliyor.",
          "Zaporą zarządzają zasady grupy organizacji.", "ファイアウォールは組織のグループ ポリシーで管理されています。",
          "방화벽이 조직의 그룹 정책으로 관리됩니다.", "Firewall dikelola oleh kebijakan grup organisasi.", "Tường lửa do chính sách nhóm của tổ chức quản lý.");
        K("t_error", "Не получилось", "Something went wrong", "Не вдалося", "操作失败", "Algo salió mal", "Algo deu errado", "Hat nicht geklappt",
          "Échec", "Non riuscito", "Olmadı", "Nie udało się", "失敗しました", "실패했습니다", "Gagal", "Không thành công");
    }

    static void Screens2() {
        K("b_on", "Включить защиту", "Turn on", "Увімкнути захист", "开启保护", "Activar", "Ativar", "Einschalten", "Activer", "Attiva",
          "Korumayı aç", "Włącz ochronę", "オンにする", "보호 켜기", "Aktifkan", "Bật bảo vệ");
        K("b_off", "Выключить", "Turn off", "Вимкнути", "关闭", "Desactivar", "Desativar", "Ausschalten", "Désactiver", "Disattiva", "Kapat",
          "Wyłącz", "オフにする", "끄기", "Matikan", "Tắt");
        K("b_update", "Обновить правила", "Update rules", "Оновити правила", "更新规则", "Actualizar reglas", "Atualizar regras", "Regeln erneuern",
          "Mettre à jour", "Aggiorna regole", "Kuralları güncelle", "Odśwież reguły", "ルールを更新", "규칙 업데이트", "Perbarui aturan", "Cập nhật quy tắc");
        K("b_retry", "Повторить", "Try again", "Повторити", "重试", "Reintentar", "Tentar de novo", "Erneut versuchen", "Réessayer", "Riprova",
          "Tekrar dene", "Spróbuj ponownie", "再試行", "다시 시도", "Coba lagi", "Thử lại");
        K("l_off", "Выключить защиту", "Turn off protection", "Вимкнути захист", "关闭保护", "Desactivar la protección", "Desativar a proteção",
          "Schutz ausschalten", "Désactiver la protection", "Disattiva la protezione", "Korumayı kapat", "Wyłącz ochronę", "保護をオフにする",
          "보호 끄기", "Matikan perlindungan", "Tắt bảo vệ");
        K("l_panic", "Снять все Kill Switch и вернуть обычный интернет", "Remove all Kill Switches and restore normal internet",
          "Зняти всі Kill Switch і повернути звичайний інтернет", "移除所有 Kill Switch 并恢复普通网络", "Quitar todos los Kill Switch y restaurar internet",
          "Remover todos os Kill Switch e restaurar a internet", "Alle Kill Switches entfernen, normales Internet zurück",
          "Retirer tous les Kill Switch et rétablir Internet", "Rimuovi tutti i Kill Switch e ripristina Internet",
          "Tüm Kill Switch’leri kaldır, normal internete dön", "Usuń wszystkie Kill Switch i przywróć internet",
          "すべての Kill Switch を外して通常の接続に戻す", "모든 Kill Switch 해제 후 인터넷 복구", "Hapus semua Kill Switch dan pulihkan internet",
          "Gỡ mọi Kill Switch và khôi phục Internet");
        K("l_emergency", "Аварийно вернуть интернет", "Emergency: restore internet", "Аварійно повернути інтернет", "紧急恢复网络",
          "Emergencia: restaurar internet", "Emergência: restaurar a internet", "Notfall: Internet wiederherstellen", "Urgence : rétablir Internet",
          "Emergenza: ripristina Internet", "Acil durum: interneti geri getir", "Awaryjnie przywróć internet", "緊急：インターネットを戻す",
          "긴급: 인터넷 복구", "Darurat: pulihkan internet", "Khẩn cấp: khôi phục Internet");
        K("ask_off", "Выключить защиту?\n\nПри обрыве VPN трафик снова пойдёт напрямую.",
          "Turn off protection?\n\nIf the VPN drops, traffic will go out directly again.",
          "Вимкнути захист?\n\nПри обриві VPN трафік знову піде напряму.",
          "关闭保护？\n\nVPN 断开时，流量将再次直连。",
          "¿Desactivar la protección?\n\nSi la VPN se cae, el tráfico volverá a salir directamente.",
          "Desativar a proteção?\n\nSe a VPN cair, o tráfego voltará a sair diretamente.",
          "Schutz ausschalten?\n\nFällt das VPN aus, geht der Verkehr wieder direkt raus.",
          "Désactiver la protection ?\n\nSi le VPN tombe, le trafic repassera en direct.",
          "Disattivare la protezione?\n\nSe la VPN cade, il traffico tornerà a uscire direttamente.",
          "Koruma kapatılsın mı?\n\nVPN koparsa trafik yine doğrudan gider.",
          "Wyłączyć ochronę?\n\nGdy VPN padnie, ruch znów pójdzie bezpośrednio.",
          "保護をオフにしますか？\n\nVPN が切れると、通信は再び直接出ていきます。",
          "보호를 끌까요?\n\nVPN이 끊기면 트래픽이 다시 직접 나갑니다.",
          "Matikan perlindungan?\n\nJika VPN putus, lalu lintas akan keluar langsung lagi.",
          "Tắt bảo vệ?\n\nKhi VPN ngắt, lưu lượng sẽ lại đi trực tiếp.");
        K("ask_panic", "Снять все Kill Switch, включая старые, и вернуть обычный интернет?\n\nЗащиты не будет, пока снова не включите её.",
          "Remove every Kill Switch, old ones included, and restore normal internet?\n\nYou won’t be protected until you turn it on again.",
          "Зняти всі Kill Switch, зокрема старі, і повернути звичайний інтернет?\n\nЗахисту не буде, доки знову не ввімкнете його.",
          "移除所有 Kill Switch（包括旧版）并恢复普通网络？\n\n重新开启之前将没有保护。",
          "¿Quitar todos los Kill Switch, incluidos los antiguos, y restaurar internet?\n\nNo habrá protección hasta que la vuelvas a activar.",
          "Remover todos os Kill Switch, inclusive os antigos, e restaurar a internet?\n\nNão haverá proteção até você ativá-la de novo.",
          "Alle Kill Switches, auch alte, entfernen und normales Internet wiederherstellen?\n\nBis zum erneuten Einschalten gibt es keinen Schutz.",
          "Retirer tous les Kill Switch, anciens compris, et rétablir Internet ?\n\nVous ne serez pas protégé tant que vous ne la réactivez pas.",
          "Rimuovere tutti i Kill Switch, anche quelli vecchi, e ripristinare Internet?\n\nNon sarai protetto finché non la riattivi.",
          "Eskiler dahil tüm Kill Switch’ler kaldırılıp normal internete dönülsün mü?\n\nYeniden açana kadar koruma olmayacak.",
          "Usunąć wszystkie Kill Switch, także stare, i przywrócić zwykły internet?\n\nDo ponownego włączenia nie będzie ochrony.",
          "古いものも含めすべての Kill Switch を外し、通常の接続に戻しますか？\n\n再びオンにするまで保護はありません。",
          "이전 것을 포함한 모든 Kill Switch를 해제하고 인터넷을 복구할까요?\n\n다시 켤 때까지 보호되지 않습니다.",
          "Hapus semua Kill Switch, termasuk yang lama, dan pulihkan internet?\n\nTidak ada perlindungan sampai Anda mengaktifkannya lagi.",
          "Gỡ mọi Kill Switch, kể cả bản cũ, và khôi phục Internet?\n\nSẽ không có bảo vệ cho đến khi bạn bật lại.");

        K("f_mode", "Режим", "Mode", "Режим", "模式", "Modo", "Modo", "Modus", "Mode", "Modalità", "Mod", "Tryb", "モード", "모드", "Mode", "Chế độ");
        K("f_server", "Сервер", "Server", "Сервер", "服务器", "Servidor", "Servidor", "Server", "Serveur", "Server", "Sunucu", "Serwer", "サーバー",
          "서버", "Server", "Máy chủ");
        K("f_tunnel", "Туннель", "Tunnel", "Тунель", "隧道", "Túnel", "Túnel", "Tunnel", "Tunnel", "Tunnel", "Tünel", "Tunel", "トンネル", "터널",
          "Terowongan", "Đường hầm");
        K("f_firewall", "Брандмауэр", "Firewall", "Брандмауер", "防火墙", "Firewall", "Firewall", "Firewall", "Pare-feu", "Firewall", "Güvenlik duvarı",
          "Zapora", "ファイアウォール", "방화벽", "Firewall", "Tường lửa");
        K("f_old", "Старые версии", "Old versions", "Старі версії", "旧版本", "Antiguas", "Antigas", "Alte Versionen", "Anciennes", "Vecchie",
          "Eski sürümler", "Stare wersje", "旧バージョン", "이전 버전", "Versi lama", "Bản cũ");
        K("v_proxy", "системный прокси", "system proxy", "системний проксі", "系统代理", "proxy del sistema", "proxy do sistema", "System-Proxy",
          "proxy système", "proxy di sistema", "sistem proxy’si", "proxy systemowe", "システム プロキシ", "시스템 프록시", "proxy sistem", "proxy hệ thống");
        K("v_works", "работает", "up", "працює", "正常", "activo", "ativo", "aktiv", "actif", "attivo", "çalışıyor", "działa", "接続中", "작동 중",
          "aktif", "hoạt động");
        K("v_nolink", "нет связи", "down", "немає зв’язку", "无连接", "sin conexión", "sem conexão", "keine Verbindung", "pas de connexion",
          "nessuna connessione", "bağlantı yok", "brak połączenia", "接続なし", "연결 없음", "tidak terhubung", "mất kết nối");
        K("v_onlyvpn", "пропускает только VPN", "VPN only", "пропускає лише VPN", "仅允许 VPN", "solo VPN", "só VPN", "nur VPN", "VPN uniquement",
          "solo VPN", "yalnızca VPN", "tylko VPN", "VPN のみ許可", "VPN만 허용", "hanya VPN", "chỉ cho VPN");
        K("v_changed", "правила изменены", "rules changed", "правила змінено", "规则已更改", "reglas cambiadas", "regras alteradas", "Regeln geändert",
          "règles modifiées", "regole modificate", "kurallar değişti", "reguły zmienione", "ルールが変更", "규칙 변경됨", "aturan berubah", "quy tắc bị đổi");
        K("v_unknown", "не определён", "unknown", "не визначено", "未确定", "desconocido", "desconhecido", "unbekannt", "inconnu", "sconosciuta",
          "belirlenemedi", "nieznany", "不明", "알 수 없음", "tidak diketahui", "không xác định");
        K("v_pick", "выберите ниже", "choose below", "оберіть нижче", "请在下方选择", "elige abajo", "escolha abaixo", "unten wählen", "choisir ci-dessous",
          "scegli sotto", "aşağıdan seçin", "wybierz poniżej", "下で選択", "아래에서 선택", "pilih di bawah", "chọn bên dưới");
        K("v_noconn", "нет соединения", "no connection", "немає з’єднання", "无连接", "sin conexión", "sem conexão", "keine Verbindung", "aucune connexion",
          "nessuna connessione", "bağlantı yok", "brak połączenia", "接続なし", "연결 없음", "tidak ada koneksi", "không có kết nối");
        K("v_old", "{0}, будут сняты", "{0}, will be removed", "{0}, буде знято", "{0} 个，将被移除", "{0}, se quitarán", "{0}, serão removidas",
          "{0}, werden entfernt", "{0}, seront retirées", "{0}, saranno rimosse", "{0}, kaldırılacak", "{0}, zostaną usunięte", "{0} 件、削除されます",
          "{0}개, 제거 예정", "{0}, akan dihapus", "{0}, sẽ được gỡ");
    }
}
}
