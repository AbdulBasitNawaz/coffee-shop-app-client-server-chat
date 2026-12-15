namespace Server;

// Holds the conversation of one customer
internal class CoffeeBot
{
    private enum Step { Coffee, Size, Quantity, Confirm }

    private static readonly (string Name, int Price)[] Menu =
    {
        ("Espresso", 300),
        ("Latte", 450),
        ("Cappuccino", 450),
        ("Mocha", 500)
    };

    private static readonly (string Name, int Extra)[] Sizes =
    {
        ("Small", 0),
        ("Medium", 100),
        ("Large", 200)
    };

    private static int lastOrderNumber = 100;

    private readonly int deviceId;
    private Step step = Step.Coffee;
    private int coffee;
    private int size;
    private int quantity;

    public CoffeeBot(int deviceId)
    {
        this.deviceId = deviceId;
    }

    public string[] Start()
    {
        return ["Welcome to the Coffee Shop!", .. ShowMenu()];
    }

    public string[] Reply(string message)
    {
        string text = message.Trim();

        if (text.Equals("menu", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("cancel", StringComparison.OrdinalIgnoreCase))
            return ShowMenu();

        switch (step)
        {
            case Step.Coffee:
                coffee = Find(text, Menu.Select(m => m.Name).ToArray());
                if (coffee < 0)
                    return ["Sorry, that is not on the menu. Type a number (1-4) or a coffee name."];
                step = Step.Size;
                return [$"{Menu[coffee].Name} selected. Which size?",
                        "1. Small   2. Medium (+Rs. 100)   3. Large (+Rs. 200)"];

            case Step.Size:
                size = Find(text, Sizes.Select(s => s.Name).ToArray());
                if (size < 0)
                    return ["Please type 1, 2 or 3, or small, medium or large."];
                step = Step.Quantity;
                return ["How many cups? (1-20)"];

            case Step.Quantity:
                if (!int.TryParse(text, out quantity) || quantity < 1 || quantity > 20)
                    return ["Please type a number from 1 to 20."];
                step = Step.Confirm;
                return [$"Your order: {Summary()}", "Confirm? (yes/no)"];

            default:
                return Confirm(text.ToLower());
        }
    }

    private string[] Confirm(string answer)
    {
        if (answer is "no" or "n")
            return ["Order cancelled.", .. ShowMenu()];

        if (answer is not ("yes" or "y"))
            return ["Please type yes or no."];

        int orderNumber = Interlocked.Increment(ref lastOrderNumber);
        Console.WriteLine($"*** ORDER #{orderNumber} from Device {deviceId}: {Summary()} ***");
        step = Step.Coffee;
        return [$"Thank you! Your order number is #{orderNumber}.",
                "Type 'menu' to order again."];
    }

    private string[] ShowMenu()
    {
        step = Step.Coffee;
        return [.. Menu.Select((m, i) => $"{i + 1}. {m.Name} - Rs. {m.Price}"),
                "Which coffee would you like?"];
    }

    private string Summary()
    {
        int total = (Menu[coffee].Price + Sizes[size].Extra) * quantity;
        return $"{quantity} x {Sizes[size].Name} {Menu[coffee].Name} = Rs. {total}";
    }

    // Accepts either the item number or its name; returns -1 if not found
    private static int Find(string text, string[] names)
    {
        if (int.TryParse(text, out int number))
            return number >= 1 && number <= names.Length ? number - 1 : -1;

        return Array.FindIndex(names, n => n.Equals(text, StringComparison.OrdinalIgnoreCase));
    }
}
