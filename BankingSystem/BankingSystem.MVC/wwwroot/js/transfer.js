// Transfer form: shows the right destination field, only offers destinations in the source's currency,
// and shows the balance before and after. The API checks all of this again; this is only guidance.
(function () {
    "use strict";

    var from = document.getElementById("From");
    var to = document.getElementById("To");
    var amount = document.getElementById("Amount");
    if (!from || !to || !amount) return;

    var boxes = {
        Own: document.getElementById("dest-own"),
        CardNumber: document.getElementById("dest-number"),
        AccountNumber: document.getElementById("dest-account")
    };
    var cardInput = document.getElementById("ToCardNumber");
    var accountInput = document.getElementById("ToAccountNumber");
    var noDestination = document.getElementById("no-destination");
    var fromHint = document.getElementById("from-hint");
    var amountHint = document.getElementById("amount-hint");
    var amountCurrency = document.getElementById("amount-currency");

    var money = new Intl.NumberFormat("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function source() {
        var option = from.options[from.selectedIndex];
        return option && option.value ? option : null;
    }

    function mode() {
        var checked = document.querySelector('input[name="DestinationMode"]:checked');
        return checked ? checked.value : "Own";
    }

    function syncMode() {
        Object.keys(boxes).forEach(function (name) { boxes[name].hidden = name !== mode(); });
    }

    // Transfers never convert money, so a destination in another currency would always be refused.
    function syncDestinations() {
        var selected = source();
        var possible = 0;

        Array.prototype.forEach.call(to.options, function (option) {
            if (!option.value) return;
            var fits = !selected || (option.dataset.currency === selected.dataset.currency && option.value !== selected.value);
            option.hidden = option.disabled = !fits;
            if (fits) possible++;
            if (!fits && option.selected) to.value = "";
        });

        noDestination.hidden = !selected || possible > 0;
        if (selected) noDestination.querySelector("[data-currency-name]").textContent = selected.dataset.currency;
    }

    function syncAmount() {
        var selected = source();
        amountCurrency.hidden = !selected;
        fromHint.hidden = !selected;
        amountHint.hidden = true;
        amountHint.classList.remove("text-danger");
        if (!selected) return;

        var currency = selected.dataset.currency;
        var balance = Number(selected.dataset.balance);
        amountCurrency.textContent = currency;
        fromHint.textContent = "Available: " + money.format(balance) + " " + currency;

        var value = Number(amount.value);
        if (!(value > 0)) return;

        amountHint.hidden = false;
        if (value > balance) {
            amountHint.classList.add("text-danger");
            amountHint.textContent = "This is more than the " + money.format(balance) + " " + currency + " available.";
        } else {
            amountHint.textContent = "Left after this transfer: " + money.format(balance - value) + " " + currency;
        }
    }

    document.querySelectorAll('input[name="DestinationMode"]').forEach(function (radio) {
        radio.addEventListener("change", syncMode);
    });
    from.addEventListener("change", function () { syncDestinations(); syncAmount(); });
    amount.addEventListener("input", syncAmount);

    // Group the typed digits in fours, keeping the caret where the person is typing.
    cardInput.addEventListener("input", function () {
        var digitsBeforeCaret = cardInput.value.slice(0, cardInput.selectionStart).replace(/\D/g, "").length;
        var digits = cardInput.value.replace(/\D/g, "").slice(0, 19);
        cardInput.value = digits.replace(/(.{4})(?=.)/g, "$1 ");

        var caret = digitsBeforeCaret + Math.floor(Math.max(digitsBeforeCaret - 1, 0) / 4);
        cardInput.setSelectionRange(caret, caret);
    });
    accountInput.addEventListener("input", function () {
        var digits = accountInput.value.replace(/\D/g, "").slice(0, 10);
        if (digits !== accountInput.value) accountInput.value = digits;
    });

    syncMode();
    syncDestinations();
    syncAmount();
})();
