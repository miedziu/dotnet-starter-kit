export function TermsPage() {
  return (
    <div className="mx-auto w-full max-w-3xl px-4 py-12 md:px-6">
      <article>
        <p className="text-xs font-semibold uppercase tracking-[0.18em] text-[var(--color-muted-foreground)]">
          1Polska
        </p>
        <h1 className="mt-3 font-display text-3xl font-semibold tracking-tight md:text-4xl">Regulamin serwisu</h1>
        <p className="mt-3 text-base leading-relaxed text-[var(--color-muted-foreground)]">
          Niniejszy regulamin określa zasady korzystania z serwisu Listy Społecznej 1Polska.
          Korzystając z serwisu, akceptujesz jego postanowienia.
        </p>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">1. Cel serwisu</h2>
          <p className="mt-3 text-base leading-relaxed">
            Serwis służy budowaniu Listy Społecznej: prezentowaniu kandydatów (reprezentantów)
            startujących niezależnie w wyborach do sejmu, zgłaszaniu i popieraniu propozycji
            (postulatów) zmian, wymianie opinii w czatach jednostek terytorialnych oraz oddawaniu
            głosów zaufania i poparcia. Głosy oddane w serwisie wyrażają bieżące poparcie i zaufanie
            użytkowników — nie są głosami w wyborach państwowych ani nie zastępują procedur
            wyborczych określonych w przepisach prawa.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">2. Konta i rejestracja</h2>
          <ul className="mt-3 list-disc space-y-2 pl-6 text-base leading-relaxed">
            <li>
              Przeglądanie publicznych treści serwisu nie wymaga konta. Konto jest wymagane do
              głosowania, dodawania kandydatów i propozycji, publikowania notatek oraz korzystania
              z czatów.
            </li>
            <li>
              Rejestrując konto, podajesz adres e-mail oraz nazwę użytkownika i samodzielnie
              ustanawiasz hasło. Odpowiadasz za bezpieczeństwo swojego konta i za działania
              podejmowane przy jego użyciu.
            </li>
            <li>
              Propozycje (postulaty) możesz dodawać nie wcześniej niż 24 godziny po pierwszym
              zalogowaniu na koncie. Obowiązuje ponadto limit jednej dodanej propozycji na dobę;
              analogiczne ograniczenie czasowe dotyczy dodawania kandydatów.
            </li>
            <li>
              Nie zakładaj kont w celu podszywania się pod inne osoby, omijania ograniczeń ani
              zakłócania działania serwisu.
            </li>
          </ul>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">3. Dopuszczalne treści</h2>
          <ul className="mt-3 list-disc space-y-2 pl-6 text-base leading-relaxed">
            <li>
              <strong>Kandydaci:</strong> profil powinien zawierać prawdziwe imię i nazwisko,
              zdjęcie twarzy oraz rzetelny opis kandydata. Kandydatów dodajemy co do zasady samych
              siebie; dodanie innej osoby wymaga jej zgody.
            </li>
            <li>
              <strong>Propozycje:</strong> postulat powinien być czytelny, jednoznaczny i
              przemyślany. Po dodaniu propozycji nie można jej samodzielnie edytować — ewentualne
              poprawki wprowadza administrator. Autor propozycji nie jest publicznie ujawniany.
            </li>
            <li>
              <strong>Czaty:</strong> rozmowy służą dyskusji o sprawach serwisu i wspólnot lokalnych.
              Obowiązuje kultura wypowiedzi; zabronione są wulgaryzmy, mowa nienawiści, spam oraz
              publikowanie cudzych danych osobowych.
            </li>
            <li>
              <strong>Notatki o kandydatach:</strong> notatki sentymentu powinny odnosić się do
              działalności i wiarygodności kandydata i nie mogą zawierać treści bezprawnych,
              zniesławiających bez podstaw ani danych prywatnych osób trzecich.
            </li>
            <li>
              W serwisie zabronione są treści bezprawne, wprowadzające w błąd, naruszające prawa
              innych osób oraz działania sabotujące serwis (m.in. masowa rejestracja fikcyjnych
              kont, automatyczne głosowanie, próby obejścia zabezpieczeń).
            </li>
          </ul>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">4. Zasady głosowania</h2>
          <ul className="mt-3 list-disc space-y-2 pl-6 text-base leading-relaxed">
            <li>
              Na daną propozycję możesz oddać jeden głos poparcia, a wobec danego kandydata —
              jeden głos: zaufania albo nieufności. Stanem neutralnym jest brak głosu; nie głosuj
              na osoby, których nie znasz.
            </li>
            <li>
              Głosy zaufania i nieufności wobec kandydatów mają charakter informacyjny i honorowy —
              wyrażają ocenę użytkowników, a nie wiążący wynik wyborczy.
            </li>
            <li>
              Własny głos możesz zmienić nie częściej niż co 30 sekund (przerwa na zmianę głosu).
              Ograniczenie to przeciwdziała sabotażowi i głosowaniu „dla zabawy”.
            </li>
            <li>
              Punkty poparcia kandydatów są zliczane odrębnie dla każdego okręgu wyborczego:
              znaczenie mają głosy oddane w okręgu, w którym kandydat startuje.
            </li>
            <li>
              Każdy głos ma ustawienie widoczności — publiczne lub prywatne. Domyślnie głosy są
              prywatne.
            </li>
          </ul>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">5. Moderacja i kary</h2>
          <ul className="mt-3 list-disc space-y-2 pl-6 text-base leading-relaxed">
            <li>
              Administratorzy i moderatorzy mają prawo edytować lub usuwać treści naruszające
              niniejszy regulamin, a w uzasadnionych przypadkach — trwale usuwać takie treści
              (hard-delete), w tym postulaty z najmniejszym poparciem oraz treści uznane za przejaw
              sabotażu inicjatywy.
            </li>
            <li>
              Moderacja może wiązać się z konsekwencjami dla reputacji użytkownika. W szczególności
              usunięcie przez administratora notatki o kandydacie obciąża jej autora karą −5
              punktów reputacji.
            </li>
            <li>
              Administrator może ograniczyć lub zablokować konto naruszające regulamin. Działania
              moderacyjne powinny być jawne — dotyczy to w szczególności sytuacji, w których
              kompetencje moderacyjne powierzono wybranym osobom.
            </li>
            <li>
              W sprawach moderacji możesz skontaktować się z administratorem serwisu (kontakt
              wskazany w polityce prywatności).
            </li>
          </ul>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">6. Punkty poleceń i reputacja</h2>
          <p className="mt-3 text-base leading-relaxed">
            Aktywność w serwisie może być nagradzana punktami poleceń, a naruszenia regulaminu —
            obniżaniem reputacji. Punkty i reputacja mają charakter wyłącznie informacyjny wewnątrz
            serwisu, nie mają wartości pieniężnej i nie podlegają wypłacie ani wymianie.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            7. Usunięcie konta i eksport danych
          </h2>
          <p className="mt-3 text-base leading-relaxed">
            W ustawieniach konta (Prywatność) możesz samodzielnie pobrać eksport swoich danych
            w formacie JSON albo rozpocząć usunięcie konta; oba działania wymagają ponownego
            podania hasła. Usunięcie konta zaczyna się od 30-dniowego okresu karencji, który
            możesz w tym czasie anulować; po jego upływie dane osobowe są usuwane, kandydatura
            znika, a dzieli Cię od serwisu wyłącznie anonimowa pozostałość po treściach, które
            mogą zostać (szczegóły w polityce prywatności). Możesz też zwrócić się do
            administratora (admin@1polska.pl) z wnioskiem dotyczącym swoich danych.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">
            8. Brak gwarancji dostępności i formatu
          </h2>
          <p className="mt-3 text-base leading-relaxed">
            Serwis jest udostępniany bez gwarancji stałej dostępności oraz bez gwarancji zachowania
            formatu, struktury i sposobu prezentacji danych. Administrator może zmieniać sposób
            działania serwisu, a treści niezgodne z regulaminem mogą zostać zmodyfikowane lub
            usunięte. Nie gwarantujemy zachowania formatu danych przy ich eksporcie ani trwałości
            historii czatów, które ze względów technicznych nie są zapisywane w sposób trwały.
          </p>
        </section>

        <section className="mt-10">
          <h2 className="font-display text-2xl font-semibold tracking-tight">9. Postanowienia końcowe</h2>
          <p className="mt-3 text-base leading-relaxed">
            Administrator może zmieniać niniejszy regulamin; aktualna wersja jest zawsze dostępna na
            tej stronie. Sprawy nieuregulowane regulaminem rozstrzyga administrator, kierując się
            celem inicjatywy, jakim jest jawne i uczciwe wyłanianie reprezentantów społeczeństwa.
          </p>
        </section>
      </article>
    </div>
  );
}
