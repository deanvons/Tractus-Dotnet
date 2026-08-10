namespace Tractus;

// SOLUTION (Challenge 3): a tiny interface with one method, to demonstrate a second
// service resolved by the container alongside DomainWiringDemo.
public interface ICatalogueSummary
{
    Task<string> DescribeAsync();
}
