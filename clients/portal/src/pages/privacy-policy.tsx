export function PrivacyPolicyPage() {
  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <article>
        <p className="text-[11.5px] font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          1Polska
        </p>
        <h1 className="mt-3 font-display text-3xl font-semibold tracking-tight md:text-4xl">
          Polityka prywatności
        </h1>
        <p className="mt-3 text-[15px] leading-relaxed text-[var(--color-muted-foreground)]">
          Niniejsza polityka wyjaśnia, jakie dane przetwarzamy w związku z korzystaniem z serwisu,
          w jakim celu i z jakim ustawieniem widoczności. Dotyczy ona konta użytkownika oraz treści
          publikowanych w serwisie: profili kandydatów, propozycji (postulatów), głosów, notatek o
          kandydatach, czatów jednostek terytorialnych oraz punktów poleceń i reputacji.
        </p>

        <aside className="mt-6 rounded-xl border border-[var(--color-border)] bg-[var(--color-muted)]/40 p-4 text-sm leading-relaxed">
          <p>
            <strong className="font-semibold">Administrator danych:</strong>{" "}
            [uzupełnij przed uruchomieniem — nazwa/podmiot i adres do korespondencji]
          </p>
          <p className="mt-2">
            <strong className="font-semibold">Kontakt w sprawach danych osobowych:</strong>{" "}
            [uzupełnij przed uruchomieniem — adres e-mail administratora]
          </p>
          <p className="mt-2 text-[var(--color-muted-foreground)]">
            Powyższe pola mają charakter konfiguracyjny i muszą zostać uzupełnione właściwymi danymi
            administratora przed publicznym uruchomieniem serwisu.
          </p>
        </aside>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">1. Jakie dane przetwarzamy</h2>
          <ul className="mt-3 list-disc space-y-3 pl-6 text-[15px] leading-relaxed">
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
          <p className="mt-3 text-[15px] leading-relaxed">
            Serwis używa plików cookie oraz danych zapisywanych w local storage przeglądarki w celu
            logowania i utrzymania sesji zalogowanego użytkownika. Bez tych mechanizmów zalogowanie
            i zarządzanie własnymi głosami nie byłoby możliwe. Usunięcie tych danych z przeglądarki
            powoduje wylogowanie.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">3. Widoczność publiczna treści</h2>
          <p className="mt-3 text-[15px] leading-relaxed">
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
          <ul className="mt-3 list-disc space-y-2 pl-6 text-[15px] leading-relaxed">
            <li>zapewnienie działania konta, logowania i bezpieczeństwa serwisu;</li>
            <li>
              umożliwienie głosowania, dodawania kandydatów i propozycji, korzystania z czatów
              oraz systemu punktów poleceń i reputacji;
            </li>
            <li>moderacja treści i ochrona serwisu przed nadużyciami i sabotażem;</li>
            <li>kontakt z użytkownikami w sprawach serwisu.</li>
          </ul>
          <p className="mt-3 text-[15px] leading-relaxed">
            Dane konta przechowujemy do czasu usunięcia konta. Wiadomości czatów powiatowych i
            gminnych przechowujemy w plikach CSV na serwerze; czaty ogólnokrajowy, wojewódzkie i
            okręgów wyborczych nie są trwale zapisywane.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">5. Twoje prawa</h2>
          <p className="mt-3 text-[15px] leading-relaxed">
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
          <p className="mt-3 text-[15px] leading-relaxed">
            Aby usunąć konto lub otrzymać kopię swoich danych, skontaktuj się z administratorem
            serwisu. Po usunięciu konta dane konta zostaną usunięte lub zanonimizowane, z wyjątkiem
            treści i zapisów, których dalsze przechowywanie jest niezbędne do moderacji, rozliczeń
            punktów reputacji albo wypełnienia obowiązków prawnych administratora.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">7. Zmiany polityki</h2>
          <p className="mt-3 text-[15px] leading-relaxed">
            Politykę prywatności możemy aktualizować w miarę rozwoju serwisu. Aktualna wersja jest
            zawsze dostępna na tej stronie.
          </p>
        </section>
      </article>
    </div>
  );
}
