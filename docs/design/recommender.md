# Film recommender (card 486)

Owner: Divyesh. Tests: Akilesh (red first). Uses Kushal's Graph (card 496).

## How the graph is built (FilmGraph.Build)

| Step | Rule |
|---|---|
| Vertices | Every film in the catalogue, even one with no edges |
| Booked together | Two different films booked by the same member: edge of weight 1 |
| Same genre | Two different films with the same genre (any case): edge of weight 3 |
| Order | Booking edges first, then genre edges. AddEdge refuses an edge that is already there, so a pair that is both keeps weight 1 |
| Unknown ids | A booked film id that is not in the catalogue is ignored |

A small weight means close. So "people who booked this also booked" counts more than "same genre".

## What the recommender gives (RecommendService)

| Method | Takes | Gives |
|---|---|---|
| ForFilm(film_id, max_age_rating, count = 3) | one film | up to count film ids, nearest first, not the film itself |
| ForMember(booked_film_ids, max_age_rating, count = 3) | the films a member booked | up to count film ids, nearest first, none they already booked; a film reached from two booked films counts with its smaller distance |

Both:
- give film ids (int[]), not Film objects. The web page looks each one up with FilmService.FindById.
- give **at most** count films: fewer if the graph has fewer reachable films, never padded.
- leave out any film with AgeRating above max_age_rating (0 = all ages, so a guest with no date of birth passes 0).
- give an empty array, never null and never an exception, for an unknown film, count 0 or less, null input, or an empty graph.

## Ties

Two films at the same distance come out lower film id first. Tests should use data without ties, except one test that checks this rule.

## Cost

One Dijkstra per starting film, O((V + E) log V). ForMember runs it once per booked film.
