export function PrivacyPolicyPage() {
  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <article>
        <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          1Polska
        </p>
        <h1 className="mt-3 font-display text-3xl font-semibold tracking-tight md:text-4xl">
          Polityka prywatności
        </h1>
        <p className="mt-3 text-base leading-relaxed text-[var(--color-muted-foreground)]">
          Niniejsza polityka wyjaśnia, jakie dane przetwarzamy w związku z korzystaniem z serwisu,
          w jakim celu i z jakim ustawieniem widoczności. Dotyczy ona konta użytkownika oraz treści
          publikowanych w serwisie: profili kandydatów, propozycji (postulatów), głosów, notatek o
          kandydatach, czatów jednostek terytorialnych oraz punktów poleceń i reputacji.
        </p>

        <aside className="mt-6 rounded-xl border border-[var(--color-border)] bg-[var(--color-muted)]/40 p-4 text-sm leading-relaxed">
          <p>
            <strong className="font-semibold">Administrator danych:</strong>{" "}
            Administrator serwisu 1Polska
          </p>
          <p className="mt-2">
            <strong className="font-semibold">Kontakt w sprawach danych osobowych:</strong>{" "}
            <a
              href="mailto:admin@1polska.pl"
              className="font-medium text-[var(--color-primary)] hover:underline"
            >
              admin@1polska.pl
            </a>
          </p>
          <p className="mt-2 text-[var(--color-muted-foreground)]">
            Wersja polityki: 1.0. Zarejestrowani użytkownicy akceptują tę wersję
            przy zakładaniu konta (data i wersja są zapisywane); o istotnych
            zmianach informujemy e-mailem, a dalsze korzystanie z serwisu
            oznacza akceptację nowej wersji.
          </p>
        </aside>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">1. Jakie dane przetwarzamy</h2>
          <ul className="mt-3 list-disc space-y-3 pl-6 text-base leading-relaxed">
            <li>
              <strong>Konto użytkownika:</strong> adres e-mail, wyświetlana nazwa (imię i nazwisko
              lub wybrana nazwa użytkownika) oraz hasło — przechowywane wyłącznie w postaci
              haszowanej, nigdy jako jawny tekst. Adres e-mail służy logowaniu i kontaktowi z
              użytkownikiem; nie jest wyświetlany publicznie.
            </li>
            <li>
              <strong>Terytorium i okręg:</strong> wybrana przez użytkownika jednostka terytorialna
              według klasyfikacji TERC (województwo, powiat, gmina) oraz powiązany z nią okręg
              wyborczy. Dane te służą dopasowaniu treści, czatów jednostek i zasad głosowania na
              kandydatów.
            </li>
            <li>
              <strong>Profile kandydatów:</strong> imię i nazwisko, zdjęcie oraz opis kandydata
              (w tym opis pełny). Profile są publiczne — może je obejrzeć każdy odwiedzający serwis,
              również bez konta. Nie dodawaj zdjęć ani danych osób trzecich bez odpowiedniej
              podstawy.
            </li>
            <li>
              <strong>Propozycje (postulaty):</strong> treść dodanej propozycji jest publiczna.
              Autor propozycji <strong>nie jest ujawniany publicznie</strong> — odwiedzający widzą
              treść i głosy, a nie osobę, która propozycję dodała.
            </li>
            <li>
              <strong>Głosy:</strong> każdy głos (poparcie propozycji, zaufanie lub nieufność wobec
              kandydata) ma ustawienie widoczności: publiczne albo prywatne. Ustawienie domyślne
              (fabryczne) to <strong>prywatny</strong>. Głos publiczny może być powiązany z Twoim
              kontem i widoczny dla innych; głos prywatny nie jest publicznie przypisany do Twojego
              konta, choć może wpływać na zagregowane sumy głosów.
            </li>
            <li>
              <strong>Notatki o kandydatach:</strong> notatki sentymentu dotyczące kandydatów są
              publikowane <strong>bez publicznej informacji o autorze</strong>. Przypisanie notatki
              do konta jest dostępne wyłącznie administratorowi (m.in. na potrzeby moderacji).
              Jeżeli administrator usunie notatkę, jej autor otrzymuje karę −5 punktów reputacji.
            </li>
            <li>
              <strong>Czaty jednostek:</strong> wiadomości na czatach powiatowych i gminnych są
              zapisywane na serwerze w plikach CSV. Czaty ogólnokrajowy, wojewódzkie oraz czaty
              okręgów wyborczych działają w pamięci serwera i nie są trwale zapisywane — ich historia
              może zniknąć po restarcie usługi.
            </li>
            <li>
              <strong>Punkty poleceń i reputacja:</strong> powiązania poleceń (linki/kody
              zaproszeń), przyznane punkty oraz zmiany reputacji wynikające z aktywności w serwisie
              i z decyzji moderacyjnych.
            </li>
            <li>
              <strong>Kontakt e-mail:</strong> jeżeli skorzystasz z adresu kontaktowego
              udostępnionego w serwisie (mailto), dobrowolnie przekazujesz nam treść swojej
              wiadomości i swój adres e-mail.
            </li>
          </ul>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            2. Pliki cookie i pamięć przeglądarki
          </h2>
          <p className="mt-3 text-base leading-relaxed">
            Serwis przechowuje w pamięci przeglądarki (local storage) dane niezbędne do
            działania: token logowania utrzymujący sesję (do czasu wylogowania lub wygaśnięcia
            sesji) oraz wybrany język interfejsu (bezterminowo, do zmiany przez użytkownika).
            Bez tych mechanizmów zalogowanie i zarządzanie własnymi głosami nie byłoby możliwe;
            usunięcie danych z przeglądarki powoduje wylogowanie. Osobno, za Twoją zgodą
            wyrażoną w banerze informacyjnym, możemy dłużej przechowywać dane o odwiedzonych
            linkach polecających (do czasu rejestracji lub wyczyszczenia danych przeglądarki).
            Nie używamy obecnie narzędzi analitycznych ani reklamowych.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">3. Widoczność publiczna treści</h2>
          <p className="mt-3 text-base leading-relaxed">
            Pamiętaj, że część aktywności w serwisie jest z założenia publiczna: profile kandydatów
            wraz ze zdjęciami, treść propozycji, wiadomości na czatach oraz notatki o kandydatach
            mogą obejrzeć inni użytkownicy, a w przypadku treści publicznych — każdy odwiedzający,
            także bez konta. Nie umieszczaj w serwisie danych wrażliwych ani cudzych danych
            osobowych, których nie masz prawa publikować. Głosy natomiast możesz w każdej chwili
            oznaczyć jako prywatne (jest to ustawienie domyślne).
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            4. Cele przetwarzania i retencja
          </h2>
          <ul className="mt-3 list-disc space-y-2 pl-6 text-base leading-relaxed">
            <li>zapewnienie działania konta, logowania i bezpieczeństwa serwisu;</li>
            <li>
              umożliwienie głosowania, dodawania kandydatów i propozycji, korzystania z czatów
              oraz systemu punktów poleceń i reputacji;
            </li>
            <li>moderacja treści i ochrona serwisu przed nadużyciami i sabotażem;</li>
            <li>kontakt z użytkownikami w sprawach serwisu.</li>
          </ul>
          <p className="mt-3 text-base leading-relaxed">
            Dane konta przechowujemy do czasu usunięcia konta (prawa do zapomnienia — patrz
            §6). Wiadomości czatów powiatowych i gminnych przechowujemy w plikach CSV na
            serwerze; czaty ogólnokrajowy, wojewódzkie i okręgów wyborczych nie są trwale
            zapisywane. Zapisy audytu i bezpieczeństwa usuwamy automatycznie po okresach:
            aktywność 30 dni, zmiany encji 90 dni, zdarzenia bezpieczeństwa (m.in. logowania,
            z adresem IP) 365 dni, wyjątki 180 dni; sesje czyścimy 30 dni po ich wygaśnięciu,
            a usunięte pliki — po 30 dniach. Kopie zapasowe mogą zawierać dane osobowe do
            czasu ich rotacji, nie dłużej niż 30 dni od usunięcia danych z systemu.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">5. Twoje prawa</h2>
          <p className="mt-3 text-base leading-relaxed">
            W zakresie określonym przepisami o ochronie danych osobowych przysługuje Ci prawo
            dostępu do swoich danych, ich sprostowania, usunięcia, ograniczenia przetwarzania,
            przenoszenia danych oraz sprzeciwu wobec przetwarzania. Możesz również wnieść skargę do
            Prezesa Urzędu Ochrony Danych Osobowych. W sprawach dotyczących Twoich danych skontaktuj
            się z administratorem pod adresem wskazanym na górze niniejszej polityki.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            6. Usunięcie konta i eksport danych
          </h2>
          <p className="mt-3 text-base leading-relaxed">
            W ustawieniach konta (Prywatność) możesz samodzielnie pobrać eksport swoich danych
            w formacie JSON (konto i profil, kandydatury oraz oddane głosy; po ponownym
            podaniu hasła) oraz rozpocząć usunięcie konta. Usunięcie zaczyna się od 30-dniowego
            okresu karencji: konto pozostaje aktywne, profil publiczny jest ukryty, a usunięcie
            możesz w tym czasie anulować. Po okresie karencji dane osobowe są usuwane,
            kandydatura znika całkowicie, oddane głosy (w tym głosy poparcia i punkty poleceń)
            są usuwane, Twoje wiadomości czatów są wymazywane, a wgrane pliki trafiają do
            usunięcia. Własne propozycje oraz notatki i głosy sentymentu wobec innych kandydatów
            mogą pozostać, ale wyłącznie bez możliwości powiązania ich z Tobą (jako „Usunięty
            użytkownik”); osoby, które poleciłeś, zachowują swoje punkty. Ten sam adres e-mail
            możesz ponownie zarejestrować dopiero po zakończeniu zapomnienia. Bez danych z
            konta nie da się cofnąć operacji po okresie karencji. Możesz też zawsze napisać do
            administratora (admin@1polska.pl), np. w sprawie ograniczenia przetwarzania lub
            sprzeciwu.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">7. Zmiany polityki</h2>
          <p className="mt-3 text-base leading-relaxed">
            Politykę prywatności możemy aktualizować w miarę rozwoju serwisu. Aktualna wersja jest
            zawsze dostępna na tej stronie.
          </p>
        </section>
      </article>
    </div>
  );
}
